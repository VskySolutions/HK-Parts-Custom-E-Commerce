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
/// The fixed catalog of optional entry fields (PHP <c>has_*</c> columns). Name, status, schedule and order
/// are always present and not listed here.
/// </summary>
public static class CmsComponentFields
{
    public static readonly IReadOnlyList<(string Key, string Label)> Catalog = new List<(string, string)>
    {
        ("slug", "URL slug"),
        ("subtitle", "Subtitle"),
        ("date", "Date"),
        ("date2", "Second date"),
        ("category", "Category"),
        ("summary", "Summary"),
        ("body", "Detail"),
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

    public static readonly string[] OrderByOptions = { "sort", "name", "date", "created" };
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
    };
}

/// <summary>Admin Layout menu item for an active component.</summary>
public class CmsComponentMenuItemDto
{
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
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int EntryCount { get; set; }

    public static CmsComponentCategoryDto From(CMSComponentCategory c, int entryCount = 0) => new()
    {
        Id = c.Id,
        ComponentId = c.ComponentId,
        Name = c.Name,
        Slug = c.Slug,
        Summary = c.Summary,
        DisplayOrder = c.DisplayOrder,
        IsActive = c.IsActive,
        EntryCount = entryCount,
    };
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
    public string Name { get; set; } = string.Empty;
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
    public List<CmsLinkRefDto> Products { get; set; } = new();
    public List<CmsLinkRefDto> ProductCategories { get; set; } = new();
    public List<CmsLinkRefDto> Pages { get; set; } = new();

    public static CmsComponentEntryDto From(CMSComponentEntry e) => new()
    {
        Id = e.Id,
        ComponentId = e.ComponentId,
        CategoryId = e.CategoryId,
        CategoryName = e.Category?.Name,
        Name = e.Name,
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
    };
}

internal static class ComponentQuery
{
    public static IQueryable<CMSComponentEntry> WithDetails(this IQueryable<CMSComponentEntry> q) => q
        .Include(e => e.Category)
        .Include(e => e.ImageMedia).Include(e => e.Image2Media).Include(e => e.DocumentMedia)
        .Include(e => e.Products).ThenInclude(p => p.Product)
        .Include(e => e.ProductCategories).ThenInclude(c => c.Category)
        .Include(e => e.Pages).ThenInclude(p => p.Page)
        .AsSplitQuery();

    /// <summary>Applies a component's ordering (sort | name | date | created | random).</summary>
    public static IOrderedQueryable<CMSComponentEntry> OrderEntries(this IQueryable<CMSComponentEntry> q, string? orderBy, bool desc)
        => (orderBy ?? "sort").ToLowerInvariant() switch
        {
            "name" => desc ? q.OrderByDescending(e => e.Name) : q.OrderBy(e => e.Name),
            "date" => desc ? q.OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedOnUtc) : q.OrderBy(e => e.Date).ThenBy(e => e.CreatedOnUtc),
            "created" => desc ? q.OrderByDescending(e => e.CreatedOnUtc) : q.OrderBy(e => e.CreatedOnUtc),
            "random" => q.OrderBy(e => Guid.NewGuid()),
            _ => desc ? q.OrderByDescending(e => e.DisplayOrder).ThenBy(e => e.Name) : q.OrderBy(e => e.DisplayOrder).ThenBy(e => e.Name),
        };
}

