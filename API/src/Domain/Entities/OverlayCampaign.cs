using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A popup campaign (Layout → Overlay Manager): when, where and to whom its overlays show. Ported from the
/// PHP overlay-manager <c>overlay_campaigns</c> table.
/// </summary>
public class OverlayCampaign : AuditableEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;

    /// <summary>newsletter | age-verify | promotion | top-banner | custom.</summary>
    public string Type { get; set; } = "custom";

    /// <summary>Days the "already seen" cookie lives (PHP default 30).</summary>
    public int CookieLifeDays { get; set; } = 30;

    /// <summary>none | seconds | pages | both | trigger | trigger_hover.</summary>
    public string DelayType { get; set; } = "none";
    public int DelaySeconds { get; set; }
    public int DelayPageViews { get; set; }

    /// <summary>Comma-separated page-view numbers the overlay may show on (PHP "Sequence Pages Allowed").</summary>
    public string? Sequence { get; set; }

    public bool LoginRequired { get; set; }

    /// <summary>0 = by selected pages, 1 = globally, 2 = by template flag (PHP <c>is_global</c>).</summary>
    public int Targeting { get; set; } = 1;

    /// <summary>Template flag a storefront page sets to opt in (Targeting = 2).</summary>
    public string? ActiveFlag { get; set; }

    /// <summary>Extra URL paths (one per line) that also show it.</summary>
    public string? UrlWhitelist { get; set; }

    /// <summary>URL paths (one per line) where it never shows.</summary>
    public string? UrlBlacklist { get; set; }

    public DateTime ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<OverlayCampaignPage> Pages { get; set; } = new List<OverlayCampaignPage>();
    public ICollection<Overlay> Overlays { get; set; } = new List<Overlay>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>CMS page a campaign targets (PHP <c>pages_flat</c>).</summary>
public class OverlayCampaignPage : BaseEntity
{
    public Guid CampaignId { get; set; }
    public OverlayCampaign? Campaign { get; set; }

    public Guid PageId { get; set; }
    public CMSPage? Page { get; set; }
}

/// <summary>One popup design inside a campaign, with its look, content and view/conversion counters.</summary>
public class Overlay : AuditableEntity, ISoftDeletable
{
    public Guid CampaignId { get; set; }
    /// <summary>PHP newsletter list settings for the overlay form (e.g. mailup / list 55 / group 1963).</summary>
    public string? EmailzSaveTo { get; set; }
    public string? EmailzListId { get; set; }
    public string? EmailzGroupId { get; set; }
    public OverlayCampaign? Campaign { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Storefront template: newsletter | age-verify | promotion | top-banner | custom.</summary>
    public string Template { get; set; } = "custom";

    public bool CloseShow { get; set; } = true;
    public bool CloseOffClick { get; set; } = true;
    public string? CloseLinkText { get; set; }

    /// <summary>CSS class whose click/hover opens the overlay (trigger delay types).</summary>
    public string? Trigger { get; set; }

    /// <summary>Scroll depth (px or %) before showing.</summary>
    public string? ScrollTo { get; set; }

    public string? ClickTracking { get; set; }

    /// <summary>desktop_mobile | desktop | mobile.</summary>
    public string Screens { get; set; } = "desktop_mobile";

    /// <summary>Minimum age for age-verify overlays.</summary>
    public int? AgeRestriction { get; set; }
    public string? BannerHeight { get; set; }

    public string? MaskColor { get; set; }
    public string? BodyColor { get; set; }
    public string? BodyBorder { get; set; }
    public string? BodyBorderRadius { get; set; }
    public string? BodyMaxWidth { get; set; }
    public string? BodyTextColor { get; set; }
    public string? BodyHeadersColor { get; set; }
    public string? BodyLinkColor { get; set; }
    public string? Styles { get; set; }

    public string? Url { get; set; }
    public string? CssClass { get; set; }
    public string? Body { get; set; }

    public Guid? BackgroundImageMediaId { get; set; }
    public Media? BackgroundImageMedia { get; set; }

    public Guid? MainImageMediaId { get; set; }
    public Media? MainImageMedia { get; set; }

    public int Views { get; set; }
    public int Conversions { get; set; }

    public bool IsActive { get; set; } = true;

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}
