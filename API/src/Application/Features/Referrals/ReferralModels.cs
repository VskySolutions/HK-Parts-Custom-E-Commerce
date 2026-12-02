using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Referrals;

/*
 * Referral -> Programs: the PHP edreamz/referral package (admin /echo/referral-link). A program is a short storefront
 * URL that counts visits and unique visits, tags the visitor's cart so the order counts as a conversion, and for a
 * "Coupon Code" program applies a coupon on the way in.
 */

public class ReferralLinkDto
{
    public Guid Id { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string LinkType { get; set; } = ReferralLinkTypes.Tracker;
    public string Slug { get; set; } = string.Empty;
    public string RedirectTo { get; set; } = string.Empty;
    public int Clicks { get; set; }
    public int UniqueClicks { get; set; }
    public int Conversions { get; set; }
    public Guid? DiscountId { get; set; }
    public string? CouponName { get; set; }
    public bool IsActive { get; set; }
    public int? LegacyId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static ReferralLinkDto From(ReferralLink e) => new()
    {
        Id = e.Id,
        ProgramName = e.ProgramName,
        LinkType = e.LinkType,
        Slug = e.Slug,
        RedirectTo = e.RedirectTo,
        Clicks = e.Clicks,
        UniqueClicks = e.UniqueClicks,
        Conversions = e.Conversions,
        DiscountId = e.DiscountId,
        CouponName = e.Discount?.Name,
        IsActive = e.IsActive,
        LegacyId = e.LegacyId,
        CreatedOnUtc = e.CreatedOnUtc,
        UpdatedOnUtc = e.UpdatedOnUtc,
    };
}

/// <summary>A coupon the program form can assign (a coupon-gated Discount and its primary code).</summary>
public record ReferralCouponOption(Guid Id, string Name, string? Code, bool IsActive);

public record ReferralOptionsDto(IReadOnlyList<ReferralTypeOption> Types, IReadOnlyList<ReferralCouponOption> Coupons);

public record ReferralTypeOption(string Value, string Label);

/// <summary>One order in a program's Conversions report (PHP conversions.blade.php columns).</summary>
public class ReferralConversionDto
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime PlacedOnUtc { get; set; }
    public string? BillTo { get; set; }
    public string? ShipTo { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public bool Paid { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class ReferralConversionReportDto
{
    public Guid ReferralLinkId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalAmount { get; set; }
    public IReadOnlyList<ReferralConversionDto> Items { get; set; } = Array.Empty<ReferralConversionDto>();
}

/// <summary>Storefront answer to a referral visit: where to send the visitor, and the coupon now on their cart.</summary>
public record ReferralVisitResult(string RedirectTo, string? AppliedCouponCode);

public enum ReferralExportFormat
{
    Csv = 0,
    Xlsx = 1,
}

internal static class ReferralLabels
{
    public static string TypeLabel(string type) => type == ReferralLinkTypes.Coupon ? "Coupon Code" : "Tracker";
}
