using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.StockNotifications;

/// <summary>
/// "Notify Me" on an out-of-stock product page (PHP <c>CustomerController::notifyStock</c>): the signed-in
/// customer is emailed once when the item is back in stock. Asking again while still waiting changes nothing.
/// </summary>
public record RequestStockNotificationCommand(Guid ProductId, Guid? ProductVariantId = null) : IRequest;

public class RequestStockNotificationCommandValidator : AbstractValidator<RequestStockNotificationCommand>
{
    public RequestStockNotificationCommandValidator() => RuleFor(x => x.ProductId).NotEmpty();
}

public class RequestStockNotificationCommandHandler : IRequestHandler<RequestStockNotificationCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;

    public RequestStockNotificationCommandHandler(IApplicationDbContext db, ICurrentUserService current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
    }

    public async Task Handle(RequestStockNotificationCommand request, CancellationToken cancellationToken)
    {
        if (_current.UserId is not Guid userId)
            throw new UnauthorizedException("Sign in to be notified when this item is back in stock.");
        var customerId = await _db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ForbiddenAccessException("The current user does not have a customer profile.");

        var product = await _db.Products.AsNoTracking()
            .Where(p => p.Id == request.ProductId && p.IsPublished)
            .Select(p => new { p.Name, HasVariants = p.Variants.Any() })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        if (request.ProductVariantId is Guid variantId)
        {
            if (!await _db.ProductVariants.AsNoTracking()
                    .AnyAsync(v => v.Id == variantId && v.ProductId == request.ProductId && v.IsEnabled, cancellationToken))
                throw new NotFoundException(nameof(ProductVariant), variantId);
        }
        else if (product.HasVariants)
        {
            throw new ConflictException("Select the options you want to be notified about.");
        }

        var key = new StockItemKey(request.ProductId, request.ProductVariantId);
        var inStock = await StockItems.InStockAsync(_db, new[] { key }, cancellationToken);
        if (inStock.TryGetValue(key, out var available) && available)
            throw new ConflictException($"{product.Name} is in stock now. Refresh the page to order it.");

        var waiting = await _db.StockNotifications
            .Where(n => n.CustomerId == customerId && n.ProductId == request.ProductId
                        && n.ProductVariantId == request.ProductVariantId
                        && n.Status == StockNotificationStatus.Pending)
            .ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            _db.StockNotifications.Add(new StockNotification
            {
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                CustomerId = customerId,
                SignedUpOnUtc = _clock.UtcNow,
                Status = StockNotificationStatus.Pending,
                SeenOutOfStock = true,
            });
        }
        else
        {
            foreach (var n in waiting)
                n.SeenOutOfStock = true;
        }
        await _db.SaveChangesAsync(cancellationToken);
    }
}
