using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

// Layout → components (PHP "components"): admin-defined content types such as Media, Features,
// Testimonials, Product Blocks and Category Banners, each with its own entries and categories.

/// <summary>One optional entry field of a component: whether it is on, and its label/help text.</summary>
public class CmsComponentFieldDto
{
    public string Key { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Help { get; set; }
}

/// <summary>
/// The fixed catalog of optional entry fields (PHP <c>has_*</c> columns). Name, alias, H1 tag, status, schedule and
/// order are always present and not listed here. summaryHeading / bodyHeading = PHP summary_heading_show /
/// body_heading_show; seo = has_seo (SEO tab); comments = has_comments.
/// </summary>
public static class CmsComponentFields
{
    public static readonly IReadOnlyList<(string Key, string Label)> Catalog = new List<(string, string)>
    {
        ("slug", "Page URL"),
        ("subtitle", "Subtitle"),
        ("date", "Date"),
        ("date2", "Second date"),
        ("category", "Categories"),
        ("summary", "Summary"),
        ("summaryHeading", "Summary heading"),
        ("body", "Detail"),
        ("bodyHeading", "Detail heading"),
        ("image", "Image"),
        ("image2", "Secondary image"),
        ("video", "Video URL"),
        ("url", "Link URL"),
        ("document", "Document"),
        ("email", "Email"),
        ("phone", "Phone"),
        ("altYn", "Yes / No option"),
        ("alt1", "Alt text 1"),
        ("alt2", "Alt text 2"),
        ("alt3", "Alt text 3"),
        ("alt4", "Alt text 4"),
        ("tags", "Tags"),
        ("featured", "Featured"),
        ("products", "Products"),
        ("productCategories", "Product categories"),
        ("pages", "Pages"),
        ("seo", "SEO tab"),
        ("comments", "Comments"),
        // Settings-tab switches without a label of their own (PHP has_address, has_latlong, has_hours, has_multi_upload).
        ("address", "Address"),
        ("latLong", "Latitude and longitude"),
        ("hours", "Hours"),
        ("multiUpload", "Multi upload"),
        // Associations tab → Category Relations (PHP has_ctg_pages / has_ctg_category). Stored only, as in PHP,
        // whose category form never used them either.
        ("ctgPages", "Categories related to pages"),
        ("ctgCategory", "Categories related to product categories"),
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Parses stored JSON and merges it over the full catalog (missing keys come back disabled).</summary>
    public static List<CmsComponentFieldDto> Parse(string? json)
    {
        List<CmsComponentFieldDto>? stored = null;
        try { stored = JsonSerializer.Deserialize<List<CmsComponentFieldDto>>(json ?? "[]", Json); }
        catch (JsonException) { /* corrupt config → defaults */ }

        var byKey = (stored ?? new()).Where(f => !string.IsNullOrEmpty(f.Key))
            .GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        return Catalog.Select(c => byKey.TryGetValue(c.Key, out var f)
            ? new CmsComponentFieldDto { Key = c.Key, Enabled = f.Enabled, Label = string.IsNullOrWhiteSpace(f.Label) ? c.Label : f.Label, Help = f.Help }
            : new CmsComponentFieldDto { Key = c.Key, Enabled = false, Label = c.Label }).ToList();
    }

    /// <summary>Normalises incoming field settings to the catalog and serialises them.</summary>
    public static string Serialize(IEnumerable<CmsComponentFieldDto>? fields)
    {
        var byKey = (fields ?? Enumerable.Empty<CmsComponentFieldDto>())
            .Where(f => !string.IsNullOrEmpty(f.Key))
            .GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var normalised = Catalog.Select(c => byKey.TryGetValue(c.Key, out var f)
            ? new CmsComponentFieldDto { Key = c.Key, Enabled = f.Enabled, Label = string.IsNullOrWhiteSpace(f.Label) ? c.Label : f.Label.Trim(), Help = string.IsNullOrWhiteSpace(f.Help) ? null : f.Help.Trim() }
            : new CmsComponentFieldDto { Key = c.Key, Enabled = false, Label = c.Label }).ToList();
        return JsonSerializer.Serialize(normalised, Json);
    }

    /// <summary>PHP-style alias: lower-case, spaces become dashes, other punctuation is dropped ("S&T Training" → "st-training").</summary>
    public static string ToAlias(string? value)
    {
        var s = (value ?? string.Empty).Trim().ToLowerInvariant();
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') sb.Append(ch);
            else if (char.IsWhiteSpace(ch)) sb.Append('-');
        }
        return sb.ToString();
    }

    /// <summary>PHP order_by: sort | name | date | created(_at) | active(_at) | subtitle.</summary>
    public static readonly string[] OrderByOptions = { "sort", "name", "date", "created", "active", "subtitle" };

    public static bool IsOn(string? fieldsJson, string key) => Parse(fieldsJson).Any(f => f.Key == key && f.Enabled);
}

public class CmsComponentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Alias { get; set; } = string.Empty;
    public string? NameLabel { get; set; }
    public string? MenuIcon { get; set; }
    public List<CmsComponentFieldDto> Fields { get; set; } = new();
    public string OrderBy { get; set; } = "sort";
    public bool OrderDescending { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int EntryCount { get; set; }
    public int CategoryCount { get; set; }

    public Guid? ParentId { get; set; }
    public string? ParentName { get; set; }
    public string? ParentAlias { get; set; }
    /// <summary>Active sub-components (managed per entry from this component's list).</summary>
    public List<CmsComponentMenuItemDto> Children { get; set; } = new();
    public string? HoursTimezone { get; set; }
    public List<CmsExtraFieldDto> ExtraFields { get; set; } = new();
    public List<CmsExtraFieldDto> CategoryFields { get; set; } = new();
    public List<CmsRelatedComponentDto> RelatedComponents { get; set; } = new();
    public List<Guid> CategoryRelatedComponents { get; set; } = new();
    public int SortByCategory { get; set; }
    public int SecurityLevel { get; set; }
    public string? SecurityType { get; set; }
    public string? SecurityCheckName { get; set; }
    public string? SecurityCheckValue { get; set; }
    public string? SecurityDeniedMessage { get; set; }

    public static CmsComponentDto From(CMSComponent c, int entryCount = 0, int categoryCount = 0) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Alias = c.Alias,
        NameLabel = c.NameLabel,
        MenuIcon = c.MenuIcon,
        Fields = CmsComponentFields.Parse(c.FieldsJson),
        OrderBy = c.OrderBy,
        OrderDescending = c.OrderDescending,
        DisplayOrder = c.DisplayOrder,
        IsActive = c.IsActive,
        EntryCount = entryCount,
        CategoryCount = categoryCount,
        ParentId = c.ParentId,
        ParentName = c.Parent?.Name,
        ParentAlias = c.Parent?.Alias,
        HoursTimezone = c.HoursTimezone,
        ExtraFields = CmsExtraFields.Parse(c.ExtraFieldsJson, CmsExtraFields.EntryCatalog),
        CategoryFields = CmsExtraFields.Parse(c.CategoryFieldsJson, CmsExtraFields.CategoryCatalog),
        RelatedComponents = CmsRelatedComponents.Parse(c.RelatedComponentsJson),
        CategoryRelatedComponents = CmsRelatedComponents.ParseIds(c.CategoryRelatedComponentsJson),
        SortByCategory = c.SortByCategory,
        SecurityLevel = c.SecurityLevel,
        SecurityType = c.SecurityType,
        SecurityCheckName = c.SecurityCheckName,
        SecurityCheckValue = c.SecurityCheckValue,
        SecurityDeniedMessage = c.SecurityDeniedMessage,
    };
}

/// <summary>Admin Layout menu item for an active component.</summary>
public class CmsComponentMenuItemDto
{
    public Guid Id { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? MenuIcon { get; set; }
}

public class CmsComponentCategoryDto
{
    public Guid Id { get; set; }
    public Guid ComponentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Summary { get; set; }
    /// <summary>PHP "Details" (HTML).</summary>
    public string? Body { get; set; }
    public string? CssClass { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int EntryCount { get; set; }
    /// <summary>Extra Category Fields values (key → string; uploads hold a Media id, resolved in <see cref="ExtraUploads"/>).</summary>
    public Dictionary<string, string?> Extra { get; set; } = new();
    public Dictionary<string, CmsUploadRefDto> ExtraUploads { get; set; } = new();

    /// <summary>Needs <c>ImageMedia</c> / <c>Image2Media</c> loaded for the picture URLs.</summary>
    public static CmsComponentCategoryDto From(CMSComponentCategory c, int entryCount = 0) => new()
    {
        Id = c.Id,
        ComponentId = c.ComponentId,
        Name = c.Name,
        Slug = c.Slug,
        Summary = c.Summary,
        Body = c.Body,
        CssClass = c.CssClass,
        ImageMediaId = c.ImageMediaId,
        ImageUrl = c.ImageMedia?.Url,
        ImageAlt = c.ImageAlt,
        Image2MediaId = c.Image2MediaId,
        Image2Url = c.Image2Media?.Url,
        Image2Alt = c.Image2Alt,
        DisplayOrder = c.DisplayOrder,
        IsActive = c.IsActive,
        EntryCount = entryCount,
        Extra = CmsExtraFields.ParseValues(c.ExtraJson),
    };
}

/// <summary>An entry of a related component linked on the Component Relations tab.</summary>
public class CmsRelatedEntryDto
{
    public Guid Id { get; set; }
    public Guid ComponentId { get; set; }
    public string? ComponentAlias { get; set; }
    public string? ComponentName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public int DisplayOrder { get; set; }
    /// <summary>The linked entry's own content; filled on the storefront detail response only.</summary>
    public CmsComponentEntryPublicDto? Entry { get; set; }
}

public class CmsLinkRefDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Sku { get; set; }
}

public class CmsComponentEntryDto
{
    public Guid Id { get; set; }
    public Guid ComponentId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    /// <summary>All component categories (PHP Categories tab); CategoryId/CategoryName are the first.</summary>
    public List<CmsLinkRefDto> Categories { get; set; } = new();
    public string Name { get; set; } = string.Empty;
    public string? Alias { get; set; }
    public string? H1Tag { get; set; }
    public string? SummaryHeading { get; set; }
    public string? BodyHeading { get; set; }
    public string? Slug { get; set; }
    public string? Subtitle { get; set; }
    public DateTime? Date { get; set; }
    public DateTime? Date2 { get; set; }
    public string? VideoUrl { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }
    public Guid? DocumentMediaId { get; set; }
    public string? DocumentUrl { get; set; }
    public string? DocumentFileName { get; set; }
    public string? Summary { get; set; }
    public string? Body { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool AltYn { get; set; }
    public string? Alt1 { get; set; }
    public string? Alt2 { get; set; }
    public string? Alt3 { get; set; }
    public string? Alt4 { get; set; }
    public string? Tags { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int CommentCount { get; set; }
    public int PendingCommentCount { get; set; }
    public List<CmsLinkRefDto> Products { get; set; } = new();
    public List<CmsLinkRefDto> ProductCategories { get; set; } = new();
    public List<CmsLinkRefDto> Pages { get; set; } = new();

    public Guid? ParentEntryId { get; set; }
    public string? ParentEntryName { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public List<CmsHoursDto> Hours { get; set; } = new();
    /// <summary>Extra Fields values (key → string; uploads hold a Media id, resolved in <see cref="ExtraUploads"/>).</summary>
    public Dictionary<string, string?> Extra { get; set; } = new();
    public Dictionary<string, CmsUploadRefDto> ExtraUploads { get; set; } = new();
    public List<CmsRelatedEntryDto> Relations { get; set; } = new();

    public static CmsComponentEntryDto From(CMSComponentEntry e) => new()
    {
        Id = e.Id,
        ComponentId = e.ComponentId,
        CategoryId = e.CategoryId,
        CategoryName = e.Category?.Name,
        Categories = e.ComponentCategories.Where(c => c.Category != null)
            .OrderBy(c => c.SortInEntry).ThenBy(c => c.Category!.DisplayOrder).ThenBy(c => c.Category!.Name)
            .Select(c => new CmsLinkRefDto { Id = c.CategoryId, Name = c.Category!.Name, Slug = c.Category.Slug }).ToList(),
        Name = e.Name,
        Alias = e.Alias,
        H1Tag = e.H1Tag,
        SummaryHeading = e.SummaryHeading,
        BodyHeading = e.BodyHeading,
        Slug = e.Slug,
        Subtitle = e.Subtitle,
        Date = e.Date,
        Date2 = e.Date2,
        VideoUrl = e.VideoUrl,
        ImageMediaId = e.ImageMediaId,
        ImageUrl = e.ImageMedia?.Url,
        ImageAlt = e.ImageAlt,
        Image2MediaId = e.Image2MediaId,
        Image2Url = e.Image2Media?.Url,
        Image2Alt = e.Image2Alt,
        Url = e.Url,
        UrlLabel = e.UrlLabel,
        UrlTarget = e.UrlTarget,
        DocumentMediaId = e.DocumentMediaId,
        DocumentUrl = e.DocumentMedia?.Url,
        DocumentFileName = e.DocumentMedia?.OriginalFileName,
        Summary = e.Summary,
        Body = e.Body,
        Email = e.Email,
        Phone = e.Phone,
        AltYn = e.AltYn,
        Alt1 = e.Alt1,
        Alt2 = e.Alt2,
        Alt3 = e.Alt3,
        Alt4 = e.Alt4,
        Tags = e.Tags,
        IsFeatured = e.IsFeatured,
        ActiveAtUtc = e.ActiveAtUtc,
        ExpireAtUtc = e.ExpireAtUtc,
        DisplayOrder = e.DisplayOrder,
        IsActive = e.IsActive,
        CreatedOnUtc = e.CreatedOnUtc,
        Products = e.Products.Where(p => p.Product != null).OrderBy(p => p.DisplayOrder)
            .Select(p => new CmsLinkRefDto { Id = p.ProductId, Name = p.Product!.Name, Slug = p.Product.Slug, Sku = p.Product.Sku }).ToList(),
        ProductCategories = e.ProductCategories.Where(c => c.Category != null)
            .Select(c => new CmsLinkRefDto { Id = c.CategoryId, Name = c.Category!.Name, Slug = c.Category.Slug }).OrderBy(c => c.Name).ToList(),
        Pages = e.Pages.Where(p => p.Page != null).OrderBy(p => p.DisplayOrder)
            .Select(p => new CmsLinkRefDto { Id = p.PageId, Name = p.Page!.Title, Slug = p.Page.Slug }).ToList(),
        ParentEntryId = e.ParentEntryId,
        ParentEntryName = e.ParentEntry?.Name,
        Address1 = e.Address1,
        Address2 = e.Address2,
        City = e.City,
        State = e.State,
        Zip = e.Zip,
        Latitude = e.Latitude,
        Longitude = e.Longitude,
        Hours = CmsHours.Parse(e.HoursJson),
        Extra = CmsExtraFields.ParseValues(e.ExtraJson),
        Relations = e.Relations.Where(r => r.RelatedEntry != null).OrderBy(r => r.DisplayOrder).ThenBy(r => r.RelatedEntry!.Name)
            .Select(r => new CmsRelatedEntryDto
            {
                Id = r.RelatedEntryId, ComponentId = r.RelatedEntry!.ComponentId, ComponentAlias = r.RelatedEntry.Component?.Alias,
                Name = r.RelatedEntry.Name, Slug = r.RelatedEntry.Slug, DisplayOrder = r.DisplayOrder,
            }).ToList(),
    };
}

internal static class ComponentQuery
{
    public static IQueryable<CMSComponentEntry> WithDetails(this IQueryable<CMSComponentEntry> q) => q
        .Include(e => e.Category)
        .Include(e => e.ParentEntry)
        .Include(e => e.ComponentCategories).ThenInclude(c => c.Category)
        .Include(e => e.ImageMedia).Include(e => e.Image2Media).Include(e => e.DocumentMedia)
        .Include(e => e.Products).ThenInclude(p => p.Product)
        .Include(e => e.ProductCategories).ThenInclude(c => c.Category)
        .Include(e => e.Pages).ThenInclude(p => p.Page)
        .Include(e => e.Relations).ThenInclude(r => r.RelatedEntry).ThenInclude(r => r!.Component)
        .AsSplitQuery();

    /// <summary>Fills <c>ExtraUploads</c> (upload slot → Media) for admin entry DTOs.</summary>
    public static async Task FillUploadsAsync(IApplicationDbContext db, IReadOnlyCollection<CmsComponentEntryDto> dtos, CancellationToken ct)
    {
        var media = await CmsExtraFields.LoadUploadsAsync(db, dtos.Select(d => (IDictionary<string, string?>)d.Extra), ct);
        foreach (var d in dtos) d.ExtraUploads = CmsExtraFields.UploadsFor(d.Extra, media);
    }

    public static async Task FillUploadsAsync(IApplicationDbContext db, IReadOnlyCollection<CmsComponentCategoryDto> dtos, CancellationToken ct)
    {
        var media = await CmsExtraFields.LoadUploadsAsync(db, dtos.Select(d => (IDictionary<string, string?>)d.Extra), ct);
        foreach (var d in dtos) d.ExtraUploads = CmsExtraFields.UploadsFor(d.Extra, media);
    }

    /// <summary>Applies a component's ordering (sort | name | date | created | active | subtitle | random).</summary>
    public static IOrderedQueryable<CMSComponentEntry> OrderEntries(this IQueryable<CMSComponentEntry> q, string? orderBy, bool desc)
        => (orderBy ?? "sort").ToLowerInvariant() switch
        {
            "name" => desc ? q.OrderByDescending(e => e.Name) : q.OrderBy(e => e.Name),
            "date" => desc ? q.OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedOnUtc) : q.OrderBy(e => e.Date).ThenBy(e => e.CreatedOnUtc),
            "created" => desc ? q.OrderByDescending(e => e.CreatedOnUtc) : q.OrderBy(e => e.CreatedOnUtc),
            "active" => desc ? q.OrderByDescending(e => e.ActiveAtUtc ?? e.CreatedOnUtc) : q.OrderBy(e => e.ActiveAtUtc ?? e.CreatedOnUtc),
            "subtitle" => desc ? q.OrderByDescending(e => e.Subtitle).ThenBy(e => e.Name) : q.OrderBy(e => e.Subtitle).ThenBy(e => e.Name),
            "random" => q.OrderBy(e => Guid.NewGuid()),
            _ => desc ? q.OrderByDescending(e => e.DisplayOrder).ThenBy(e => e.Name) : q.OrderBy(e => e.DisplayOrder).ThenBy(e => e.Name),
        };
}


/// <summary>PHP <c>sort_by_category</c> values (Manage Components → Associations → Category Sort).</summary>
public static class CmsCategorySort
{
    public const int None = 0;
    /// <summary>Each category orders its own entries (category list → Sort entries); category pages list them in that order.</summary>
    public const int EntriesByCategory = 1;
    /// <summary>Each entry orders its own categories (entry → Categories → selected order); the first is the main one.</summary>
    public const int CategoriesByEntry = 2;
}
