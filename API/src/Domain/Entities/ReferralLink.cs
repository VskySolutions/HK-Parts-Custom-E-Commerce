using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A referral program (admin Referral → Programs): a short storefront URL that counts visits, tags the visitor's
/// cart so a resulting order counts as a conversion, and can apply a coupon on the way in. Ported from the PHP
/// <c>edreamz/referral</c> package's <c>referral_link</c> table.
/// </summary>
public class ReferralLink : AuditableEntity
{
    /// <summary>PHP <c>program_name</c> (max 50).</summary>
    public string ProgramName { get; set; } = string.Empty;

    /// <summary><c>tracker</c> (count visits only) or <c>coupon</c> (also applies <see cref="DiscountId"/>'s code).</summary>
    public string LinkType { get; set; } = ReferralLinkTypes.Tracker;

    /// <summary>The URL segment a visitor opens (<c>/{slug}</c> or <c>/r/{slug}</c>). Unique; fixed once created, like PHP.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Where the visitor is sent after the visit is counted (a site path or a full URL).</summary>
    public string RedirectTo { get; set; } = string.Empty;

    public int Clicks { get; set; }
    public int UniqueClicks { get; set; }
    public int Conversions { get; set; }

    /// <summary>The coupon (a coupon-gated Discount, PHP <c>coupon_id</c>) applied to the cart for a coupon program.</summary>
    public Guid? DiscountId { get; set; }
    public Discount? Discount { get; set; }

    /// <summary>PHP <c>status</c>: an inactive program's URL answers 404.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The PHP <c>referral_link.id</c> for migrated rows (null for programs created here).</summary>
    public int? LegacyId { get; set; }

    public ICollection<ReferralVisit> Visits { get; set; } = new List<ReferralVisit>();
}

/// <summary>One visit through a referral URL (PHP <c>referral_visit</c>).</summary>
public class ReferralVisit : BaseEntity
{
    public Guid ReferralLinkId { get; set; }
    public ReferralLink? ReferralLink { get; set; }

    public string? IpAddress { get; set; }

    /// <summary>The visitor's long-lived browser id (PHP's <c>referral</c> cookie uuid); a first visit per id counts as unique.</summary>
    public string VisitorId { get; set; } = string.Empty;

    public DateTime VisitedOnUtc { get; set; }
}

public static class ReferralLinkTypes
{
    public const string Tracker = "tracker";
    public const string Coupon = "coupon";

    public static readonly IReadOnlyList<string> All = new[] { Tracker, Coupon };
}
