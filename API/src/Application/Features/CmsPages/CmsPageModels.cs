using System.Linq.Expressions;
using System.Text.Json;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>A content tab (PHP tab_labelN / tabN).</summary>
public class CmsPageTabDto
{
    public string Label { get; set; } = string.Empty;
    public string? Body { get; set; }
    public int Sort { get; set; }
}

/// <summary>Full view of a CMS content page (content, publish status, grouping, PHP Pages settings).</summary>
public class CmsPageDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>Central SEO metadata — populated only by the public storefront lookup (null in admin views).</summary>
    public HKPartsEcommerce.Application.Features.Seo.StorefrontSeoDto? Seo { get; set; }

    public CmsContentStatus Status { get; set; }

    public Guid? PageGroupId { get; set; }

    /// <summary>Resolved name of the owning group (null when ungrouped or the group was removed).</summary>
    public string? PageGroupName { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Whether the storefront shows this page in its site navigation (PHP "Display in Site Navigation").</summary>
    public bool ShowInTopBar { get; set; }

    /// <summary>Whether the storefront lists this page in the footer navigation (bottom bar).</summary>
    public bool ShowInFooter { get; set; }

    /// <summary>Pre-seeded informational pages are protected from deletion; the UI hides the delete action.</summary>
    public bool IsSystemPage { get; set; }

    // ---- PHP Pages module ----
    public Guid? ParentId { get; set; }
    public string? ParentTitle { get; set; }
    public string Template { get; set; } = CmsPageRules.DefaultTemplate;
    public string? CssClass { get; set; }
    public string? MenuText { get; set; }
    public bool DisplayInSitemap { get; set; }
    public string? ShortDescription { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? Embed { get; set; }
    public string? Styles { get; set; }
    public string? Scripts { get; set; }
    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanEditUrl { get; set; }
    public bool CanStyle { get; set; }
    public bool CanScript { get; set; }
    public bool CanHaveSubpages { get; set; }
    public List<CmsPageTabDto> Tabs { get; set; } = new();

    /// <summary>Page attribute values keyed by slot (alt1, wysiwyg1, select1, text1, upload1 …).</summary>
    public Dictionary<string, string?> Extra { get; set; } = new();

    /// <summary>Upload slots resolved to their files (admin previews).</summary>
    public Dictionary<string, CmsUploadRefDto> ExtraUploads { get; set; } = new();

    /// <summary>Admin list only: saved drafts / restore points.</summary>
    public int DraftCount { get; set; }

    /// <summary>Admin list only: number of sub-pages.</summary>
    public int ChildCount { get; set; }

    /// <summary>Whether the page is on the website right now (Published and inside its active/expiry window).</summary>
    public bool IsLive { get; set; }

    /// <summary>Requires Parent, PageGroup, Image and Image2 to be loaded for the resolved names/URLs.</summary>
    public static CmsPageDto From(CMSPage p, DateTime? now = null) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Slug = p.Slug,
        Body = p.Body,
        Status = p.Status,
        PageGroupId = p.PageGroupId,
        PageGroupName = p.PageGroup?.Name,
        DisplayOrder = p.DisplayOrder,
        ShowInTopBar = p.ShowInTopBar,
        ShowInFooter = p.ShowInFooter,
        IsSystemPage = p.IsSystemPage,
        ParentId = p.ParentId,
        ParentTitle = p.Parent?.Title,
        Template = string.IsNullOrWhiteSpace(p.Template) ? CmsPageRules.DefaultTemplate : p.Template,
        CssClass = p.CssClass,
        MenuText = p.MenuText,
        DisplayInSitemap = p.DisplayInSitemap,
        ShortDescription = p.ShortDescription,
        ImageMediaId = p.ImageMediaId,
        ImageUrl = p.Image?.Url,
        ImageAlt = p.ImageAlt,
        Image2MediaId = p.Image2MediaId,
        Image2Url = p.Image2?.Url,
        Image2Alt = p.Image2Alt,
        Embed = p.Embed,
        Styles = p.Styles,
        Scripts = p.Scripts,
        ActiveAtUtc = p.ActiveAtUtc,
        ExpireAtUtc = p.ExpireAtUtc,
        CanEdit = p.CanEdit,
        CanDelete = p.CanDelete,
        CanEditUrl = p.CanEditUrl,
        CanStyle = p.CanStyle,
        CanScript = p.CanScript,
        CanHaveSubpages = p.CanHaveSubpages,
        Tabs = CmsPageRules.ParseTabs(p.TabsJson),
        Extra = CmsExtraFields.ParseValues(p.ExtraJson),
        IsLive = CmsPageRules.IsLiveNow(p, now ?? DateTime.UtcNow),
    };

    /// <summary>Resolves the upload slots of the given DTOs in one round-trip.</summary>
    public static async Task FillUploadsAsync(IApplicationDbContext db, IReadOnlyCollection<CmsPageDto> dtos, CancellationToken ct)
    {
        var media = await CmsExtraFields.LoadUploadsAsync(db, dtos.Select(d => (IDictionary<string, string?>)d.Extra), ct);
        if (media.Count == 0) return;
        foreach (var d in dtos) d.ExtraUploads = CmsExtraFields.UploadsFor(d.Extra, media);
    }
}

/// <summary>Visibility, templates, tabs and permission rules shared by the CMS page handlers.</summary>
public static class CmsPageRules
{
    public const string DefaultTemplate = "1column";

    /// <summary>The PHP HK theme's page templates (resources/views/themes/base/*.blade.php).</summary>
    public static readonly string[] Templates = { "1column", "content", "home", "search", "sitemap" };

    public const int MaxTabs = 20;

    /// <summary>Published and inside the active/expiry window (PHP is_active + active_at + expire_at).</summary>
    public static Expression<Func<CMSPage, bool>> IsLive(DateTime now)
        => p => p.Status == CmsContentStatus.Published
            && (p.ActiveAtUtc == null || p.ActiveAtUtc <= now)
            && (p.ExpireAtUtc == null || p.ExpireAtUtc > now);

    public static bool IsLiveNow(CMSPage p, DateTime now)
        => p.Status == CmsContentStatus.Published
            && (p.ActiveAtUtc == null || p.ActiveAtUtc <= now)
            && (p.ExpireAtUtc == null || p.ExpireAtUtc > now);

    /// <summary>"Edreamz only" settings in PHP were limited to the developer role; here that is SuperAdmin.</summary>
    public static bool IsSuperAdmin(ICurrentUserService user) => user.IsInRole("SuperAdmin");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static List<CmsPageTabDto> ParseTabs(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try
        {
            return (JsonSerializer.Deserialize<List<CmsPageTabDto>>(json, Json) ?? new())
                .OrderBy(t => t.Sort).ToList();
        }
        catch (JsonException) { return new(); }
    }

    /// <summary>Drops empty tabs, keeps at most 20, and numbers them 1..n in their sort order.</summary>
    public static string? SerializeTabs(IEnumerable<CmsPageTabDto>? tabs)
    {
        if (tabs is null) return null;
        var clean = tabs
            .Where(t => !string.IsNullOrWhiteSpace(t.Label) || !string.IsNullOrWhiteSpace(t.Body))
            .Select((t, i) => (t, i))
            .OrderBy(x => x.t.Sort).ThenBy(x => x.i)
            .Take(MaxTabs)
            .Select((x, i) => new CmsPageTabDto { Label = (x.t.Label ?? string.Empty).Trim(), Body = string.IsNullOrWhiteSpace(x.t.Body) ? null : x.t.Body, Sort = i + 1 })
            .ToList();
        return clean.Count == 0 ? null : JsonSerializer.Serialize(clean, Json);
    }

    /// <summary>Throws when <paramref name="parentId"/> is not a valid parent for <paramref name="pageId"/>.</summary>
    public static async Task ValidateParentAsync(IApplicationDbContext db, Guid? pageId, Guid? parentId, Guid? currentParentId, CancellationToken ct)
    {
        if (parentId is not Guid pid) return;
        if (pid == pageId)
            throw new Common.Exceptions.ConflictException("A page can't be its own parent.");

        var parent = await db.CMSPages.AsNoTracking().Where(p => p.Id == pid)
            .Select(p => new { p.Id, p.CanHaveSubpages }).FirstOrDefaultAsync(ct)
            ?? throw new Common.Exceptions.NotFoundException(nameof(CMSPage), pid);

        // PHP only listed pages that can have sub-pages; keep an existing parent even if that was switched off later.
        if (!parent.CanHaveSubpages && pid != currentParentId)
            throw new Common.Exceptions.ConflictException("The selected parent page can't have sub-pages.");

        if (pageId is not Guid id) return;
        // Walk up from the new parent; reaching this page means a cycle.
        var cursor = (Guid?)pid;
        for (var depth = 0; cursor is Guid c && depth < 50; depth++)
        {
            if (c == id) throw new Common.Exceptions.ConflictException("A page can't be moved under one of its own sub-pages.");
            cursor = await db.CMSPages.AsNoTracking().Where(p => p.Id == c).Select(p => p.ParentId).FirstOrDefaultAsync(ct);
        }
    }

    public static IQueryable<CMSPage> WithDetails(this IQueryable<CMSPage> q)
        => q.Include(p => p.PageGroup).Include(p => p.Parent).Include(p => p.Image).Include(p => p.Image2);
}

/// <summary>Global page attribute configuration (PHP content_pages_attributes / echo/pages-attributes).</summary>
public class CmsPageAttributeConfigDto
{
    /// <summary>"Turn on Attributes?" — shows the Page Attributes block on every page.</summary>
    public bool HasAttributes { get; set; }

    /// <summary>"Has Tabs?" — shows the Tabs tab on every page.</summary>
    public bool HasTabs { get; set; }

    public List<CmsExtraFieldDto> Fields { get; set; } = new();
}

public static class CmsPageAttributeConfig
{
    public const string SettingKey = "Cms.PageAttributes";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed class Stored
    {
        public bool HasAttributes { get; set; }
        public bool HasTabs { get; set; }
        public JsonElement? Fields { get; set; }
    }

    public static async Task<CmsPageAttributeConfigDto> LoadAsync(ISettingsService settings, CancellationToken ct)
        => Parse(await settings.GetValueAsync(SettingKey, ct));

    public static CmsPageAttributeConfigDto Parse(string? json)
    {
        Stored? s = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try { s = JsonSerializer.Deserialize<Stored>(json, Json); } catch (JsonException) { s = null; }
        }
        return new CmsPageAttributeConfigDto
        {
            HasAttributes = s?.HasAttributes ?? false,
            HasTabs = s?.HasTabs ?? false,
            Fields = CmsExtraFields.Parse(s?.Fields?.GetRawText(), CmsExtraFields.PageCatalog),
        };
    }

    public static string Serialize(CmsPageAttributeConfigDto config)
        => JsonSerializer.Serialize(new
        {
            config.HasAttributes,
            config.HasTabs,
            Fields = JsonDocument.Parse(CmsExtraFields.Serialize(config.Fields, CmsExtraFields.PageCatalog)).RootElement,
        }, Json);
}

/// <summary>
/// The content part of a page that drafts save and publish (PHP content_pages_drafts columns): settings such as
/// parent, URL, status, dates and permissions are not part of a draft.
/// </summary>
public class CmsPageContent
{
    public string Title { get; set; } = string.Empty;
    public string? Template { get; set; }
    public string? CssClass { get; set; }
    public string? ShortDescription { get; set; }
    public string? Body { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Alt { get; set; }
    public string? Embed { get; set; }
    public string? Styles { get; set; }
    public string? Scripts { get; set; }
    public List<CmsPageTabDto> Tabs { get; set; } = new();
    public Dictionary<string, string?> Extra { get; set; } = new();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static CmsPageContent From(CMSPage p) => new()
    {
        Title = p.Title,
        Template = p.Template,
        CssClass = p.CssClass,
        ShortDescription = p.ShortDescription,
        Body = p.Body,
        ImageMediaId = p.ImageMediaId,
        ImageAlt = p.ImageAlt,
        Image2MediaId = p.Image2MediaId,
        Image2Alt = p.Image2Alt,
        Embed = p.Embed,
        Styles = p.Styles,
        Scripts = p.Scripts,
        Tabs = CmsPageRules.ParseTabs(p.TabsJson),
        Extra = CmsExtraFields.ParseValues(p.ExtraJson),
    };

    /// <summary>Writes the snapshot onto the page. Styles / scripts only change when the caller may edit them.</summary>
    public void ApplyTo(CMSPage p, bool canStyle, bool canScript)
    {
        if (!string.IsNullOrWhiteSpace(Title)) p.Title = Title.Trim();
        p.Template = CmsPageRules.Templates.Contains(Template) ? Template! : (string.IsNullOrWhiteSpace(p.Template) ? CmsPageRules.DefaultTemplate : p.Template);
        p.CssClass = Clean(CssClass);
        p.ShortDescription = Clean(ShortDescription);
        p.Body = Clean(Body);
        p.ImageMediaId = ImageMediaId;
        p.ImageAlt = Clean(ImageAlt);
        p.Image2MediaId = Image2MediaId;
        p.Image2Alt = Clean(Image2Alt);
        p.Embed = Clean(Embed);
        if (canStyle) p.Styles = Clean(Styles);
        if (canScript) p.Scripts = Clean(Scripts);
        p.TabsJson = CmsPageRules.SerializeTabs(Tabs);
        p.ExtraJson = CmsExtraFields.SerializeValues(Extra, CmsExtraFields.PageCatalog);
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static CmsPageContent Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<CmsPageContent>(json, Json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
