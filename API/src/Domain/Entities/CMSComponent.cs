using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// An admin-defined content type (Layout → Media / Features / Testimonials / Product Blocks / Category
/// Banners …). Each component switches optional entry fields on/off and relabels them through
/// <see cref="FieldsJson"/>. Ported from the PHP <c>components</c> table (its <c>has_*</c> / <c>label_*</c> /
/// <c>help_*</c> columns became one JSON list).
/// </summary>
public class CMSComponent : AuditableEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Unique URL/lookup key, e.g. "testimonials". Admin route is /layout/components/{alias}.</summary>
    public string Alias { get; set; } = string.Empty;

    /// <summary>Label for the entry Name field (PHP <c>label_name</c>), e.g. "Author".</summary>
    public string? NameLabel { get; set; }

    /// <summary>Material icon shown in the admin Layout menu.</summary>
    public string? MenuIcon { get; set; }

    /// <summary>
    /// JSON array of <c>{ key, enabled, label, help }</c> — one per optional entry field
    /// (slug, subtitle, date, image, products …). Unknown keys are ignored.
    /// </summary>
    public string FieldsJson { get; set; } = "[]";

    /// <summary>Default storefront ordering of entries: sort | name | date | created.</summary>
    public string OrderBy { get; set; } = "sort";
    public bool OrderDescending { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CMSComponentCategory> Categories { get; set; } = new List<CMSComponentCategory>();
    public ICollection<CMSComponentEntry> Entries { get; set; } = new List<CMSComponentEntry>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>A category inside one component (e.g. Media → "Press releases").</summary>
public class CMSComponentCategory : AuditableEntity, ISoftDeletable
{
    public Guid ComponentId { get; set; }
    public CMSComponent? Component { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Summary { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>One record of a component. Which columns are used depends on the component's fields.</summary>
public class CMSComponentEntry : AuditableEntity, ISoftDeletable
{
    public Guid ComponentId { get; set; }
    public CMSComponent? Component { get; set; }

    public Guid? CategoryId { get; set; }
    public CMSComponentCategory? Category { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Subtitle { get; set; }

    public DateTime? Date { get; set; }
    public DateTime? Date2 { get; set; }

    public string? VideoUrl { get; set; }

    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }

    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }

    public Guid? DocumentMediaId { get; set; }
    public Media? DocumentMedia { get; set; }

    public string? Summary { get; set; }
    public string? Body { get; set; }

    public string? Email { get; set; }
    public string? Phone { get; set; }

    public bool AltYn { get; set; }
    public string? Alt1 { get; set; }
    public string? Alt2 { get; set; }
    public string? Alt3 { get; set; }
    public string? Alt4 { get; set; }

    /// <summary>Comma-separated tags.</summary>
    public string? Tags { get; set; }

    public bool IsFeatured { get; set; }

    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CMSComponentEntryProduct> Products { get; set; } = new List<CMSComponentEntryProduct>();
    public ICollection<CMSComponentEntryCategory> ProductCategories { get; set; } = new List<CMSComponentEntryCategory>();
    public ICollection<CMSComponentEntryPage> Pages { get; set; } = new List<CMSComponentEntryPage>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>Catalog product linked to an entry (Product Blocks).</summary>
public class CMSComponentEntryProduct : BaseEntity
{
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public int DisplayOrder { get; set; }
}

/// <summary>Catalog category an entry is shown on (Category Banners).</summary>
public class CMSComponentEntryCategory : BaseEntity
{
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
}

/// <summary>CMS page an entry is attached to (PHP <c>components_relations</c>), with its order on that page.</summary>
public class CMSComponentEntryPage : BaseEntity
{
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }

    public Guid PageId { get; set; }
    public CMSPage? Page { get; set; }

    public int DisplayOrder { get; set; }
}
