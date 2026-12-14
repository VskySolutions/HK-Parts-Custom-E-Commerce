using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.ProductReviews;
using HKPartsEcommerce.Application.Features.Settings;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.FollowupEmails;

// ------------------------------------------------------------------ cart restore (PHP /abandoned-cart/{token}/{rule})

public record RestoreFollowupCartResult(bool Restored, string? SessionId, bool RequiresLogin);

/// <summary>
/// The abandoned-cart email's "Check out now" link. Marks the cart as brought back by the rule (counted as the rule's
/// conversion when it is ordered) and returns the guest cart's session id for the browser to adopt; a customer's cart
/// opens after sign-in. An expired / unknown link or an already ordered cart returns Restored = false.
/// </summary>
public record RestoreFollowupCartCommand(string? Token) : IRequest<RestoreFollowupCartResult>;

public class RestoreFollowupCartCommandHandler : IRequestHandler<RestoreFollowupCartCommand, RestoreFollowupCartResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IFollowupLinkTokenService _tokens;

    public RestoreFollowupCartCommandHandler(IApplicationDbContext db, IFollowupLinkTokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<RestoreFollowupCartResult> Handle(RestoreFollowupCartCommand request, CancellationToken ct)
    {
        if (!_tokens.TryValidate(request.Token, FollowupEmailComposer.CartLinkKind, out var cartId, out var ruleId))
            return new RestoreFollowupCartResult(false, null, false);

        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.Id == cartId && !c.IsCheckedOut, ct);
        if (cart is null || !await _db.CartItems.AnyAsync(i => i.CartId == cartId, ct))
            return new RestoreFollowupCartResult(false, null, false);

        if (ruleId is { } r && await _db.FollowupRules.AnyAsync(x => x.Id == r, ct))
        {
            cart.FollowupRuleId = r;
            await _db.SaveChangesAsync(ct);
        }

        return cart.CustomerId is null
            ? new RestoreFollowupCartResult(true, cart.SessionId, false)
            : new RestoreFollowupCartResult(true, null, true);
    }
}

// ------------------------------------------------------------------ review an order (PHP /followup-review)

public class FollowupReviewOrderDto
{
    public string OrderNumber { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public List<FollowupReviewItemDto> Items { get; set; } = new();
}

public class FollowupReviewItemDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }

    /// <summary>Already reviewed from this order (or by this customer): shown as done.</summary>
    public bool AlreadyReviewed { get; set; }
}

/// <summary>The items of the order a review-request email links to (signed token, no sign-in).</summary>
public record GetFollowupReviewOrderQuery(string? Token) : IRequest<FollowupReviewOrderDto>;

public class GetFollowupReviewOrderQueryHandler : IRequestHandler<GetFollowupReviewOrderQuery, FollowupReviewOrderDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IFollowupLinkTokenService _tokens;

    public GetFollowupReviewOrderQueryHandler(IApplicationDbContext db, IFollowupLinkTokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<FollowupReviewOrderDto> Handle(GetFollowupReviewOrderQuery request, CancellationToken ct)
    {
        var order = await FollowupReviewAccess.OrderAsync(_db, _tokens, request.Token, ct);
        var lines = await _db.OrderLineItems.AsNoTracking().Where(l => l.OrderId == order.Id)
            .OrderByDescending(l => l.UnitPrice)
            .Select(l => new { l.ProductId, l.ProductName })
            .ToListAsync(ct);
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();

        var reviewable = await _db.Products.AsNoTracking().Where(p => productIds.Contains(p.Id) && p.ReviewsEnabled)
            .Select(p => new
            {
                p.Id,
                p.Name,
                Image = p.Pictures.OrderBy(x => x.DisplayOrder).Select(x => x.Media!.Url).FirstOrDefault(),
            })
            .ToDictionaryAsync(p => p.Id, ct);
        var reviewed = await FollowupReviewAccess.ReviewedProductIdsAsync(_db, order.Id, order.CustomerId, productIds, ct);

        return new FollowupReviewOrderDto
        {
            OrderNumber = order.OrderNumber,
            FirstName = order.FirstName,
            Items = lines.Where(l => reviewable.ContainsKey(l.ProductId)).DistinctBy(l => l.ProductId)
                .Select(l => new FollowupReviewItemDto
                {
                    ProductId = l.ProductId,
                    Name = reviewable[l.ProductId].Name,
                    ImageUrl = reviewable[l.ProductId].Image,
                    AlreadyReviewed = reviewed.Contains(l.ProductId),
                }).ToList(),
        };
    }
}

public record FollowupReviewInput(Guid ProductId, int Rating, string? Title, string? Body);

/// <summary>
/// Saves the reviews written on the review-request page (PHP ReviewController@followupEmail): one per product of the
/// order, by the order's customer (or a guest), under the display name given. Products already reviewed from this order
/// or by this customer, or with reviews switched off, are skipped. Approval and staff notification follow Catalog Config.
/// </summary>
public record SubmitFollowupReviewsCommand(string? Token, string DisplayName, List<FollowupReviewInput> Reviews) : IRequest<int>;

public class SubmitFollowupReviewsCommandValidator : AbstractValidator<SubmitFollowupReviewsCommand>
{
    public SubmitFollowupReviewsCommandValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Reviews).NotEmpty().Must(r => r.Count <= 100);
        RuleForEach(x => x.Reviews).ChildRules(r =>
        {
            r.RuleFor(x => x.Rating).InclusiveBetween(1, 5);
            r.RuleFor(x => x.Title).MaximumLength(200);
            r.RuleFor(x => x.Body).MaximumLength(4000);
        });
    }
}

public class SubmitFollowupReviewsCommandHandler : IRequestHandler<SubmitFollowupReviewsCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly IFollowupLinkTokenService _tokens;
    private readonly ISettingsService _settings;
    private readonly IEmailEnqueuer _emails;
    private readonly IDateTimeProvider _clock;
    private readonly ISpamFilter _spam;
    private readonly IEmailTemplateSender? _templates;

    public SubmitFollowupReviewsCommandHandler(IApplicationDbContext db, IFollowupLinkTokenService tokens, ISettingsService settings,
        IEmailEnqueuer emails, IDateTimeProvider clock, ISpamFilter spam, IEmailTemplateSender? templates = null)
    {
        _db = db;
        _tokens = tokens;
        _settings = settings;
        _emails = emails;
        _clock = clock;
        _spam = spam;
        _templates = templates;
    }

    public async Task<int> Handle(SubmitFollowupReviewsCommand request, CancellationToken ct)
    {
        var order = await FollowupReviewAccess.OrderAsync(_db, _tokens, request.Token, ct);
        var name = request.DisplayName.Trim();

        var wanted = request.Reviews.GroupBy(r => r.ProductId).Select(g => g.First()).ToList();
        var ids = wanted.Select(r => r.ProductId).ToList();
        var onOrder = await _db.OrderLineItems.AsNoTracking().Where(l => l.OrderId == order.Id && ids.Contains(l.ProductId))
            .Select(l => l.ProductId).Distinct().ToListAsync(ct);
        var products = await _db.Products.AsNoTracking().Where(p => onOrder.Contains(p.Id) && p.ReviewsEnabled)
            .ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        var reviewed = await FollowupReviewAccess.ReviewedProductIdsAsync(_db, order.Id, order.CustomerId, ids, ct);

        var toAdd = wanted.Where(r => products.ContainsKey(r.ProductId) && !reviewed.Contains(r.ProductId)).ToList();
        if (toAdd.Count == 0) return 0;

        await _spam.EnsureNotSpamAsync(new SpamCheckRequest("product-review", order.Email, name,
            string.Join("\n", toAdd.Select(r => $"{r.Title} {r.Body}")),
            new Dictionary<string, string?> { ["displayName"] = name }), ct);

        var requireApproval = await CatalogSettingsReader.GetBoolAsync(_settings, CatalogSettingKeys.ReviewRequireApproval, true, ct);
        var added = new List<ProductReview>();
        foreach (var r in toAdd)
        {
            var review = new ProductReview
            {
                ProductId = r.ProductId,
                CustomerId = order.CustomerId,
                OrderId = order.Id,
                Rating = r.Rating,
                Title = string.IsNullOrWhiteSpace(r.Title) ? null : r.Title.Trim(),
                Body = (r.Body ?? string.Empty).Trim(),
                ReviewerName = name,
                Status = requireApproval ? ReviewStatus.Pending : ReviewStatus.Approved,
                ModeratedOnUtc = requireApproval ? null : _clock.UtcNow,
            };
            _db.ProductReviews.Add(review);
            added.Add(review);
        }
        await _db.SaveChangesAsync(ct);

        foreach (var review in added)
            await ReviewNotifications.NotifyStaffAsync(_db, _settings, _templates, _emails, products[review.ProductId], review, ct);
        return added.Count;
    }
}

internal static class FollowupReviewAccess
{
    public sealed record ReviewOrder(Guid Id, string OrderNumber, Guid? CustomerId, string? FirstName, string? Email);

    public static async Task<ReviewOrder> OrderAsync(IApplicationDbContext db, IFollowupLinkTokenService tokens, string? token, CancellationToken ct)
    {
        if (!tokens.TryValidate(token, FollowupEmailComposer.ReviewLinkKind, out var orderId, out _))
            throw new NotFoundException("This review link is invalid or has expired.");
        return await db.Orders.AsNoTracking().Where(o => o.Id == orderId)
            .Select(o => new ReviewOrder(o.Id, o.OrderNumber, o.CustomerId,
                o.ShippingAddress != null ? o.ShippingAddress.FirstName : null,
                o.ShippingAddress != null ? o.ShippingAddress.Email : null))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("This review link is invalid or has expired.");
    }

    /// <summary>Products already reviewed from this order, or (signed-in customers) by this customer (pending / approved).</summary>
    public static async Task<HashSet<Guid>> ReviewedProductIdsAsync(IApplicationDbContext db, Guid orderId, Guid? customerId,
        List<Guid> productIds, CancellationToken ct)
        => (await db.ProductReviews.AsNoTracking()
                .Where(r => productIds.Contains(r.ProductId)
                            && (r.OrderId == orderId
                                || (customerId != null && r.CustomerId == customerId
                                    && (r.Status == ReviewStatus.Pending || r.Status == ReviewStatus.Approved))))
                .Select(r => r.ProductId)
                .ToListAsync(ct))
            .ToHashSet();
}
