using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Cart;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Referrals;

/// <summary>
/// Storefront: a visitor opened a referral URL (PHP <c>Referral\Classes\Handler::process</c>). Logs the visit,
/// bumps the visit count (and the unique count on this browser's first visit), tags the visitor's cart so the
/// order counts as a conversion, applies the program's coupon for a Coupon Code program, and answers where to
/// send the visitor. An unknown or inactive program returns <c>null</c> (the controller answers 404, as in PHP).
/// It is not an exception: the storefront probes every bare <c>/{slug}</c> here before falling back to CMS
/// pages, categories and products, so a miss is the normal path for links like <c>/about-us</c>.
/// </summary>
/// <param name="VisitorId">The browser's long-lived referral id (PHP's 360-day <c>referral</c> cookie).</param>
/// <param name="SessionId">The guest cart session; without one the visit is counted but no cart is tagged.</param>
public record TrackReferralVisitCommand(string Slug, string VisitorId, string? SessionId = null) : IRequest<ReferralVisitResult?>;

public class TrackReferralVisitCommandValidator : AbstractValidator<TrackReferralVisitCommand>
{
    public TrackReferralVisitCommandValidator()
    {
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(255);
        RuleFor(x => x.VisitorId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SessionId).MaximumLength(100);
    }
}

public class TrackReferralVisitCommandHandler : IRequestHandler<TrackReferralVisitCommand, ReferralVisitResult?>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;

    public TrackReferralVisitCommandHandler(IApplicationDbContext db, ICurrentUserService current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
    }

    public async Task<ReferralVisitResult?> Handle(TrackReferralVisitCommand request, CancellationToken ct)
    {
        var slug = request.Slug.Trim();
        var link = await _db.ReferralLinks.AsNoTracking().FirstOrDefaultAsync(l => l.Slug == slug, ct);
        if (link is null || !link.IsActive)
            return null;

        var visitorId = request.VisitorId.Trim();
        var firstVisit = !await _db.ReferralVisits.AnyAsync(v => v.ReferralLinkId == link.Id && v.VisitorId == visitorId, ct);

        _db.ReferralVisits.Add(new ReferralVisit
        {
            ReferralLinkId = link.Id,
            VisitorId = visitorId,
            IpAddress = _current.IpAddress,
            VisitedOnUtc = _clock.UtcNow,
        });

        // Atomic increments, so concurrent visits never lose a count.
        var counters = _db.ReferralLinks.Where(l => l.Id == link.Id);
        if (firstVisit)
            await counters.ExecuteUpdateAsync(s => s
                .SetProperty(l => l.Clicks, l => l.Clicks + 1)
                .SetProperty(l => l.UniqueClicks, l => l.UniqueClicks + 1), ct);
        else
            await counters.ExecuteUpdateAsync(s => s.SetProperty(l => l.Clicks, l => l.Clicks + 1), ct);

        string? appliedCoupon = null;
        if (!string.IsNullOrWhiteSpace(request.SessionId))
        {
            var cart = await CartResolver.ResolveOrCreateAsync(_db, _current, request.SessionId, ct);
            cart.ReferralLinkId = link.Id;

            // PHP copies the coupon onto the quote without checking it; checkout re-validates every coupon anyway.
            if (link.LinkType == ReferralLinkTypes.Coupon && link.DiscountId is Guid discountId)
            {
                var codes = await _db.CouponCodes.AsNoTracking()
                    .Where(c => c.DiscountId == discountId && c.Discount!.IsActive)
                    .ToListAsync(ct);
                var code = Promotions.PromotionWriter.PrimaryCode(codes);
                if (code is { IsActive: true })
                {
                    cart.AppliedCouponCode = code.Code;
                    appliedCoupon = code.Code;
                }
            }
        }

        await _db.SaveChangesAsync(ct);
        return new ReferralVisitResult(link.RedirectTo, appliedCoupon);
    }
}

/// <summary>
/// PHP <c>Handler::postOrder</c>: a placed order that came through a referral URL counts as one conversion.
/// <see cref="Checkout.OrderPlaced"/> is raised once per placed and paid order.
/// </summary>
public class CountReferralConversionOnOrderPlaced : INotificationHandler<Checkout.OrderPlaced>
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<CountReferralConversionOnOrderPlaced> _logger;

    public CountReferralConversionOnOrderPlaced(IApplicationDbContext db, ILogger<CountReferralConversionOnOrderPlaced> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(Checkout.OrderPlaced notification, CancellationToken ct)
    {
        try
        {
            var referralId = await _db.Orders.AsNoTracking()
                .Where(o => o.Id == notification.OrderId)
                .Select(o => o.ReferralLinkId)
                .FirstOrDefaultAsync(ct);
            if (referralId is Guid id)
                await _db.ReferralLinks.Where(l => l.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.Conversions, l => l.Conversions + 1), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Best-effort like the other OrderPlaced handlers: a counter must never fail a paid order.
            _logger.LogWarning(ex, "Referral conversion count failed for order {OrderId}", notification.OrderId);
        }
    }
}
