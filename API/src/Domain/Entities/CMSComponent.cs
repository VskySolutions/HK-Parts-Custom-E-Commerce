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

    /// <summary>
    /// Parent component (PHP <c>parent_id</c>). A sub-component's entries belong to one entry of the parent
    /// (<see cref="CMSComponentEntry.ParentEntryId"/>) and are managed from the parent's entry list, not the menu.
    /// </summary>
    public Guid? ParentId { get; set; }
    public CMSComponent? Parent { get; set; }

    /// <summary>IANA/PHP timezone the entry hours are entered in (PHP <c>hours_timezone</c>), e.g. "America/New_York".</summary>
    public string? HoursTimezone { get; set; }

    /// <summary>
    /// JSON list of the "Extra Fields" tab slots (PHP alt5–20, alt_wysiwyg1–10, alt_yn2–5, select1–10, upload1–10,
    /// text1–5): <c>{ key, enabled, label, help, selectType, options, showHeading }</c>. Values live in
    /// <see cref="CMSComponentEntry.ExtraJson"/>.
    /// </summary>
    public string ExtraFieldsJson { get; set; } = "[]";

    /// <summary>Same as <see cref="ExtraFieldsJson"/> for categories (PHP <c>components_category_config</c>).</summary>
    public string CategoryFieldsJson { get; set; } = "[]";

    /// <summary>JSON list of related components (PHP <c>components_siblings</c>): <c>{ componentId, isSortable }</c>.</summary>
    public string RelatedComponentsJson { get; set; } = "[]";

    /// <summary>JSON list of component ids whose categories relate to this component's categories (PHP <c>components_category_siblings</c>).</summary>
    public string CategoryRelatedComponentsJson { get; set; } = "[]";

    /// <summary>PHP <c>sort_by_category</c>: 0 = none, 1 = sort entries by category, 2 = sort categories by entry.</summary>
    public int SortByCategory { get; set; }

    /// <summary>PHP <c>security_level</c>: 0 = none, 1 = all entries, 2 = images/files only.</summary>
    public int SecurityLevel { get; set; }

    /// <summary>"cookie" or "session" (PHP <c>security_type</c>).</summary>
    public string? SecurityType { get; set; }
    public string? SecurityCheckName { get; set; }
    public string? SecurityCheckValue { get; set; }
    public string? SecurityDeniedMessage { get; set; }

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

    /// <summary>PHP category "Details" (HTML), shown under the summary on the category page.</summary>
    public string? Body { get; set; }
    /// <summary>PHP "Custom Class": a CSS class put on the category page wrapper.</summary>
    public string? CssClass { get; set; }

    /// <summary>PHP category image (Media Center list header) and its alt text.</summary>
    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }
    /// <summary>PHP "Secondary Image" and its alt text.</summary>
    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    /// <summary>Values of the component's "Extra Category Fields" (JSON object key → string).</summary>
    public string? ExtraJson { get; set; }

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

    /// <summary>Internal key (PHP <c>alias</c>), auto-generated from the name. Not unique.</summary>
    public string? Alias { get; set; }

    /// <summary>Page heading override (PHP <c>h1_tag</c>); the storefront falls back to the name.</summary>
    public string? H1Tag { get; set; }

    /// <summary>Heading shown above the summary (PHP <c>summary_heading</c>).</summary>
    public string? SummaryHeading { get; set; }

    /// <summary>Heading shown above the detail/body (PHP <c>body_heading</c>).</summary>
    public string? BodyHeading { get; set; }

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

    /// <summary>Entry of the parent component this entry belongs to (sub-components only, PHP entry <c>parent_id</c>).</summary>
    public Guid? ParentEntryId { get; set; }
    public CMSComponentEntry? ParentEntry { get; set; }

    // PHP has_address / has_latlong.
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    /// <summary>PHP has_hours: JSON list of 7 days <c>{ day, start, end, lunchStart, lunchEnd }</c> ("HH:mm").</summary>
    public string? HoursJson { get; set; }

    /// <summary>Values of the component's "Extra Fields" (JSON object key → string; uploads hold a Media id).</summary>
    public string? ExtraJson { get; set; }

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Entries of related components linked to this one (PHP Component Relations tab).</summary>
    public ICollection<CMSComponentEntryRelation> Relations { get; set; } = new List<CMSComponentEntryRelation>();

    public ICollection<CMSComponentEntryProduct> Products { get; set; } = new List<CMSComponentEntryProduct>();
    public ICollection<CMSComponentEntryCategory> ProductCategories { get; set; } = new List<CMSComponentEntryCategory>();
    public ICollection<CMSComponentEntryPage> Pages { get; set; } = new List<CMSComponentEntryPage>();

    /// <summary>Component categories (PHP Categories tab — many per entry). <see cref="CategoryId"/> mirrors the first one.</summary>
    public ICollection<CMSComponentEntryComponentCategory> ComponentCategories { get; set; } = new List<CMSComponentEntryComponentCategory>();
    public ICollection<CMSComponentComment> Comments { get; set; } = new List<CMSComponentComment>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>An entry of a related component linked to an entry (PHP <c>components_relations</c> item_type 'sibling').</summary>
public class CMSComponentEntryRelation : BaseEntity
{
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }

    public Guid RelatedEntryId { get; set; }
    public CMSComponentEntry? RelatedEntry { get; set; }

    public int DisplayOrder { get; set; }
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

/// <summary>Component category linked to an entry (PHP <c>components_relations</c> item_type 'category').</summary>
public class CMSComponentEntryComponentCategory : BaseEntity
{
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }
    public Guid CategoryId { get; set; }
    public CMSComponentCategory? Category { get; set; }

    /// <summary>Position of the entry within the category (PHP "Sort Entries" per category, component Category Sort = 1).</summary>
    public int SortInCategory { get; set; }
    /// <summary>Position of the category within the entry (PHP entry "Sort Selected", Category Sort = 2); the first is the entry's main category.</summary>
    public int SortInEntry { get; set; }
}

/// <summary>
/// A category's relations (PHP <c>components/category-related</c>, stored in <c>components_relations</c> as item types
/// page_category, category_category and rel_{alias}_category): pages, other categories of the same component, and
/// entries of the components ticked under Associations → Category relations. <see cref="Kind"/> says what
/// <see cref="TargetId"/> points at. Entries of the component itself are its ordinary entry ↔ category links instead.
/// </summary>
public class CMSComponentCategoryRelation : BaseEntity
{
    public const string KindPage = "page";
    public const string KindCategory = "category";
    public const string KindEntry = "entry";

    public Guid CategoryId { get; set; }
    public CMSComponentCategory? Category { get; set; }
    /// <summary>page | category | entry.</summary>
    public string Kind { get; set; } = KindPage;
    /// <summary>CMSPage, CMSComponentCategory or CMSComponentEntry id, by <see cref="Kind"/>.</summary>
    public Guid TargetId { get; set; }
    public int DisplayOrder { get; set; }
}

/// <summary>
/// A visitor comment on an entry (PHP <c>components_comments</c>). Visitor comments start unapproved;
/// admin replies point at the comment they answer and are approved straight away.
/// </summary>
public class CMSComponentComment : AuditableEntity, ISoftDeletable
{
    public Guid ComponentId { get; set; }
    public Guid EntryId { get; set; }
    public CMSComponentEntry? Entry { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public Guid? ReplyToId { get; set; }
    public CMSComponentComment? ReplyTo { get; set; }
    /// <summary>Written by staff from the admin (an answer to a visitor comment).</summary>
    public bool IsAdminReply { get; set; }
    public string? IpAddress { get; set; }

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}
