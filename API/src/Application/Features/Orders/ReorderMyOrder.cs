using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Cart;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// "Reorder" on the customer's order history: puts every line of one of their own orders back into their
/// cart, at today's price. Each line goes through the normal <see cref="AddItemCommand"/>, so the same rules
/// apply as adding it by hand (published, variant still sold, stock / backorder, min/max quantity, custom
/// inputs, gift certificate details). A line that cannot be added is skipped and reported with the reason;
/// the others are still added. Lines already in the cart have their quantity increased.
/// </summary>
public record ReorderMyOrderCommand(Guid Id) : IRequest<ReorderResultDto>;

public class ReorderResultDto
{
    /// <summary>Order lines that were put into the cart.</summary>
    public int AddedCount { get; set; }

    /// <summary>Order lines that could not be added, with the reason shown to the buyer.</summary>
    public List<ReorderSkippedLineDto> Skipped { get; set; } = new();

    /// <summary>The buyer's cart after the reorder.</summary>
    public CartDto Cart { get; set; } = new();
}

public class ReorderSkippedLineDto
{
    public string ProductName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public class ReorderMyOrderCommandHandler : IRequestHandler<ReorderMyOrderCommand, ReorderResultDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ISender _mediator;

    public ReorderMyOrderCommandHandler(IApplicationDbContext db, ICurrentUserService current, ISender mediator)
    {
        _db = db;
        _current = current;
        _mediator = mediator;
    }

    public async Task<ReorderResultDto> Handle(ReorderMyOrderCommand request, CancellationToken cancellationToken)
    {
        if (_current.UserId is not Guid userId)
            throw new UnauthorizedException();

        var customerId = await _db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ForbiddenAccessException("The current user does not have a customer profile.");

        // Only the signed-in customer's own order (same rule as the order detail).
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id && o.CustomerId == customerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        var result = new ReorderResultDto();
        foreach (var line in order.Lines.Where(l => l.Quantity > 0))
        {
            var customInputs = CustomAttributes.Parse(line.CustomAttributesJson)
                .Select(a => new CustomAttributeInput(a.AttributeId, a.Value))
                .ToList();
            try
            {
                await _mediator.Send(new AddItemCommand(
                    line.ProductId,
                    line.ProductVariantId,
                    line.Quantity,
                    SessionId: null, // a signed-in buyer's cart is resolved from their identity
                    CustomAttributes: customInputs.Count > 0 ? customInputs : null,
                    GcSenderName: line.GcSenderName,
                    GcSenderEmail: line.GcSenderEmail,
                    GcRecipientName: line.GcRecipientName,
                    GcRecipientEmail: line.GcRecipientEmail,
                    GcMessage: line.GcMessage), cancellationToken);
                result.AddedCount++;
            }
            catch (NotFoundException)
            {
                result.Skipped.Add(Skip(line, "This product is no longer available."));
            }
            catch (ConflictException ex)
            {
                // Unpublished, variant withdrawn, out of stock, quote-only, quantity limits...
                result.Skipped.Add(Skip(line, ex.Message));
            }
            catch (ValidationException ex)
            {
                var first = ex.Errors.Values.SelectMany(v => v).FirstOrDefault();
                result.Skipped.Add(Skip(line, first ?? "This item could not be added to the cart."));
            }
        }

        result.Cart = await _mediator.Send(new GetCartQuery(), cancellationToken);
        return result;
    }

    private static ReorderSkippedLineDto Skip(OrderLineItem line, string reason) =>
        new() { ProductName = line.ProductName, Reason = reason };
}
