using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A reusable HTML snippet the storefront pulls in by <see cref="Alias"/> (Layout → Blocks). Ported from the
/// PHP <c>content_blocks</c> table.
/// </summary>
public class CMSContentBlock : AuditableEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Unique lookup key used by templates, e.g. "footer-about".</summary>
    public string Alias { get; set; } = string.Empty;

    public string? Body { get; set; }

    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }

    public bool IsActive { get; set; } = true;

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>
/// A scheduled promotional panel (Layout → Marketing Panels): caption, link, two images, video/embed and a
/// downloadable file. Ported from the PHP <c>marketing_panels</c> table.
/// </summary>
public class CMSMarketingPanel : AuditableEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;
    public string? CssClass { get; set; }
    public string? Caption { get; set; }

    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }

    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }

    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    public string? VideoUrl { get; set; }
    public string? Embed { get; set; }

    /// <summary>Optional downloadable file (PHP "File Upload").</summary>
    public Guid? UploadMediaId { get; set; }
    public Media? UploadMedia { get; set; }

    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>
/// A call-to-action box (Layout → CTAs) placed in a named <see cref="Location"/> on selected CMS pages, with
/// its own order per page. Ported from the PHP <c>marketing_ctas</c> + <c>marketing_ctas_pages</c> tables.
/// </summary>
public class CMSCta : AuditableEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Body { get; set; }

    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }

    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }

    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    public string? CssClass { get; set; }

    /// <summary>Placement key on the page, e.g. "sidebar", "content-bottom".</summary>
    public string? Location { get; set; }

    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CMSCtaPage> Pages { get; set; } = new List<CMSCtaPage>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>A CTA shown on a CMS page, with its order on that page.</summary>
public class CMSCtaPage : BaseEntity
{
    public Guid CtaId { get; set; }
    public CMSCta? Cta { get; set; }

    public Guid PageId { get; set; }
    public CMSPage? Page { get; set; }

    public int DisplayOrder { get; set; }
}
