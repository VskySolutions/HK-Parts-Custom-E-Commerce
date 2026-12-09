using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A storefront section that renders the entries of one <see cref="CMSComponent"/> with a named template
/// (Layout → Widgets), placed on CMS pages. Ported from the PHP <c>components_widget</c> table.
/// </summary>
public class CMSWidget : AuditableEntity, ISoftDeletable
{
    public Guid? ComponentId { get; set; }
    public CMSComponent? Component { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Summary { get; set; }
    public string? Body { get; set; }
    public string? CssClass { get; set; }

    /// <summary>Storefront template key, e.g. "testimonials-full-fader", "features-section".</summary>
    public string? Template { get; set; }

    /// <summary>Only show featured entries.</summary>
    public bool FeaturedOnly { get; set; }

    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }

    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    public string? Embed { get; set; }
    public string? Styles { get; set; }
    public string? Scripts { get; set; }

    /// <summary>Entry ordering override: "" (component default) | sort | name | date | created | random.</summary>
    public string? OrderBy { get; set; }
    public bool OrderDescending { get; set; }

    /// <summary>Maximum entries to show (PHP default 100).</summary>
    public int Limit { get; set; } = 100;

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CMSWidgetPage> Pages { get; set; } = new List<CMSWidgetPage>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>A widget placed on a CMS page, with optional per-page heading/summary overrides.</summary>
public class CMSWidgetPage : BaseEntity
{
    public Guid WidgetId { get; set; }
    public CMSWidget? Widget { get; set; }

    public Guid PageId { get; set; }
    public CMSPage? Page { get; set; }

    public string? Heading { get; set; }
    public string? Summary { get; set; }
    public string? CssClass { get; set; }

    // PHP components_widget_pages body / image / image2 / image_alt / image2_alt / category: per-page content
    // for this placement (Pages → Widgets → "Page Content").
    public string? Body { get; set; }
    public Guid? ImageMediaId { get; set; }
    public Media? ImageMedia { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public Media? Image2Media { get; set; }
    public string? Image2Alt { get; set; }

    /// <summary>A category of the widget's component (only offered when the component has categories).</summary>
    public Guid? CategoryId { get; set; }
    public CMSComponentCategory? Category { get; set; }

    /// <summary>Where on the page it renders (PHP <c>components_widget_pages.location</c>): after_content,
    /// upper_body, middle_body or lower_body. See <c>CmsWidgetLocations</c>.</summary>
    public string Location { get; set; } = "after_content";

    public int DisplayOrder { get; set; }
}
