using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Features.Referrals;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>
/// Referral -> Programs (PHP edreamz/referral): a visit counts once per visit and once per browser as unique,
/// tags the guest cart (and applies a Coupon Code program's coupon), and a placed order through it is a conversion.
/// </summary>
public class ReferralProgramTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    private async Task<ReferralLinkDto> CreateAsync(string name, string type = ReferralLinkTypes.Tracker, Guid? discountId = null, string? slug = null)
    {
        using var db = NewContext();
        return await new SaveReferralLinkCommandHandler(db)
            .Handle(new SaveReferralLinkCommand(null, name, type, "/shop/category/rifles", slug, discountId), CancellationToken.None);
    }

    private async Task<ReferralVisitResult> VisitAsync(string slug, string visitor, string? session = null)
    {
        using var db = NewContext();
        return await new TrackReferralVisitCommandHandler(db, new FakeCurrentUser(), new FixedClock(Now))
            .Handle(new TrackReferralVisitCommand(slug, visitor, session), CancellationToken.None);
    }

    [Fact]
    public async Task Visits_count_every_time_and_unique_once_per_browser()
    {
        var link = await CreateAsync("Summer Sale");
        Assert.Equal("summer-sale", link.Slug);

        await VisitAsync("summer-sale", "browser-a");
        await VisitAsync("summer-sale", "browser-a");
        var result = await VisitAsync("SUMMER-SALE", "browser-b");

        Assert.Equal("/shop/category/rifles", result.RedirectTo);
        using var db = NewContext();
        var saved = await db.ReferralLinks.AsNoTracking().SingleAsync(l => l.Id == link.Id);
        Assert.Equal(3, saved.Clicks);
        Assert.Equal(2, saved.UniqueClicks);
        Assert.Equal(3, await db.ReferralVisits.CountAsync(v => v.ReferralLinkId == link.Id));
    }

    [Fact]
    public async Task Duplicate_url_and_inactive_program_are_refused()
    {
        await CreateAsync("Spring", slug: "spring-promo");
        await Assert.ThrowsAsync<ConflictException>(() => CreateAsync("Other", slug: "spring-promo"));

        var off = await CreateAsync("Off");
        using (var db = NewContext())
        {
            await new SaveReferralLinkCommandHandler(db).Handle(
                new SaveReferralLinkCommand(off.Id, "Off", ReferralLinkTypes.Tracker, "/", null, null, IsActive: false), CancellationToken.None);
        }
        await Assert.ThrowsAsync<NotFoundException>(() => VisitAsync(off.Slug, "browser-a"));
        await Assert.ThrowsAsync<NotFoundException>(() => VisitAsync("no-such-program", "browser-a"));
    }

    [Fact]
    public async Task Coupon_program_tags_the_cart_with_its_code_and_order_counts_as_conversion()
    {
        Guid discountId;
        using (var db = NewContext())
        {
            var discount = new Discount
            {
                Name = "Ten off",
                Scope = DiscountScope.CartTotal,
                Type = DiscountType.Percentage,
                Value = 10,
                IsActive = true,
                RequiresCoupon = true,
            };
            discount.CouponCodes.Add(new CouponCode { Code = "REF10", UsageType = CouponUsageType.Unlimited, IsActive = true });
            db.Discounts.Add(discount);
            await db.SaveChangesAsync();
            discountId = discount.Id;
        }

        var link = await CreateAsync("Partner", ReferralLinkTypes.Coupon, discountId);
        var result = await VisitAsync(link.Slug, "browser-a", "guest-session-1");
        Assert.Equal("REF10", result.AppliedCouponCode);

        Guid orderId;
        using (var db = NewContext())
        {
            var cart = await db.Carts.AsNoTracking().SingleAsync(c => c.SessionId == "guest-session-1");
            Assert.Equal(link.Id, cart.ReferralLinkId);
            Assert.Equal("REF10", cart.AppliedCouponCode);

            var order = new Order { OrderNumber = "REF-1", PlacedOnUtc = Now, ReferralLinkId = cart.ReferralLinkId, TotalAmount = 90m };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            orderId = order.Id;
        }

        using (var db = NewContext())
        {
            await new CountReferralConversionOnOrderPlaced(db, NullLogger<CountReferralConversionOnOrderPlaced>.Instance)
                .Handle(new OrderPlaced(orderId, "REF-1", 90m, null, null), CancellationToken.None);
        }

        using (var db = NewContext())
        {
            Assert.Equal(1, (await db.ReferralLinks.AsNoTracking().SingleAsync(l => l.Id == link.Id)).Conversions);
            var report = await new GetReferralConversionsQueryHandler(db)
                .Handle(new GetReferralConversionsQuery(link.Id, Now.Date, Now.Date), CancellationToken.None);
            var row = Assert.Single(report.Items);
            Assert.Equal("REF-1", row.OrderNumber);
            Assert.Equal(90m, report.TotalAmount);
        }
    }

    [Fact]
    public void Coupon_program_requires_a_coupon_and_redirect_must_be_a_path_or_http_url()
    {
        var validator = new SaveReferralLinkCommandValidator();
        Assert.False(validator.Validate(new SaveReferralLinkCommand(null, "X", ReferralLinkTypes.Coupon, "/")).IsValid);
        Assert.False(validator.Validate(new SaveReferralLinkCommand(null, "X", ReferralLinkTypes.Tracker, "//evil.example")).IsValid);
        Assert.False(validator.Validate(new SaveReferralLinkCommand(null, "X", ReferralLinkTypes.Tracker, "javascript:alert(1)")).IsValid);
        Assert.False(validator.Validate(new SaveReferralLinkCommand(null, "X", ReferralLinkTypes.Tracker, "/", "bad slug")).IsValid);
        Assert.True(validator.Validate(new SaveReferralLinkCommand(null, "X", ReferralLinkTypes.Tracker, "https://hkparts.com/sale", "promo_1")).IsValid);
    }
}
