using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>A database-backed content page (Privacy Policy, About Us, FAQ, ...) with SEO metadata and a
/// publish lifecycle (WO-54). CMS-owned: table name is <c>CMSPages</c>.</summary>
public class CMSPage : AuditableEntity, ISoftDeletable
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Body { get; set; }

    // SEO metadata lives in the central SeoMetadata table keyed by (SeoEntityType.CmsPage, Id).

    public CmsContentStatus Status { get; set; } = CmsContentStatus.Draft;

    /// <summary>Optional organising group (drives footer/nav link columns).</summary>
    public Guid? PageGroupId { get; set; }
    public CMSPageGroup? PageGroup { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Show this page as a quick-access link in the storefront top bar (mega-menu row).</summary>
    public bool ShowInTopBar { get; set; }

    /// <summary>Include this page in the storefront footer navigation (bottom bar). Defaults on so
    /// existing grouped pages keep rendering there.</summary>
    public bool ShowInFooter { get; set; } = true;

    /// <summary>Pre-seeded informational pages are flagged so the UI can protect them from deletion.</summary>
    public bool IsSystemPage { get; set; }

    // ---- PHP Pages module (content_pages) ----

    /// <summary>Parent page (PHP parent_id). Drives the admin tree, breadcrumbs and the side navigation of
    /// the "content" template. Slugs stay flat.</summary>
    public Guid? ParentId { get; set; }
    public CMSPage? Parent { get; set; }
    public ICollection<CMSPage> Children { get; set; } = new List<CMSPage>();

    /// <summary>View template (PHP theme templates): 1column, content, home, search, sitemap.</summary>
    public string Template { get; set; } = "1column";

    /// <summary>Custom CSS class added to the page wrapper.</summary>
    public string? CssClass { get; set; }

    /// <summary>Navigation text; the title is used when empty.</summary>
    public string? MenuText { get; set; }

    /// <summary>Listed on the sitemap (sitemap.xml and the sitemap template page).</summary>
    public bool DisplayInSitemap { get; set; } = true;

    public string? ShortDescription { get; set; }

    /// <summary>Header image (PHP image).</summary>
    public Guid? ImageMediaId { get; set; }
    public Media? Image { get; set; }
    public string? ImageAlt { get; set; }

    /// <summary>Secondary image (PHP image2).</summary>
    public Guid? Image2MediaId { get; set; }
    public Media? Image2 { get; set; }
    public string? Image2Alt { get; set; }

    /// <summary>Embed object markup (video players, maps, …).</summary>
    public string? Embed { get; set; }

    /// <summary>Custom page styles, including the &lt;style&gt; tags. Editable only when <see cref="CanStyle"/>.</summary>
    public string? Styles { get; set; }

    /// <summary>Custom page scripts, including the &lt;script&gt; tags. Editable only when <see cref="CanScript"/>.</summary>
    public string? Scripts { get; set; }

    /// <summary>The page shows on the website from this time (null = immediately).</summary>
    public DateTime? ActiveAtUtc { get; set; }

    /// <summary>The page stops showing at this time (null = never expires).</summary>
    public DateTime? ExpireAtUtc { get; set; }

    // "Edreamz only" settings — changed by SuperAdmin only; they restrict everyone else.
    public bool CanEdit { get; set; } = true;
    public bool CanDelete { get; set; } = true;
    public bool CanEditUrl { get; set; } = true;
    public bool CanStyle { get; set; }
    public bool CanScript { get; set; }
    public bool CanHaveSubpages { get; set; } = true;

    /// <summary>Content tabs (PHP tab_label1–20 / tab1–20): JSON [{ label, body, sort }].</summary>
    public string? TabsJson { get; set; }

    /// <summary>Page attribute values (PHP alt/wysiwyg/select/text/upload slots), keyed by slot. The slot set
    /// is configured globally under CMS → Pages → Page attributes.</summary>
    public string? ExtraJson { get; set; }

    public ICollection<CMSPageDraft> Drafts { get; set; } = new List<CMSPageDraft>();

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
}

/// <summary>A saved copy of a page's content (PHP content_pages_drafts). "draft" = work in progress,
/// "restore" = a restore point; publishing a draft first saves the live content as a restore point.</summary>
public class CMSPageDraft : AuditableEntity
{
    public Guid PageId { get; set; }
    public CMSPage? Page { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>"draft" or "restore".</summary>
    public string DraftType { get; set; } = "draft";

    /// <summary>The content snapshot (see CmsPageContent in the Application layer).</summary>
    public string ContentJson { get; set; } = "{}";

    public string? CreatedByName { get; set; }
}
