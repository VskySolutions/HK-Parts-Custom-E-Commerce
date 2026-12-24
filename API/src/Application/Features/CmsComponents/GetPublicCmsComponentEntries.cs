using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Seo;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>An enabled Extra Fields value as the storefront shows it (select values carry their option labels).</summary>
public class CmsPublicExtraFieldDto
{
    public string Key { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    /// <summary>WYSIWYG / text area heading (only when the slot shows one and it was filled in).</summary>
    public string? Heading { get; set; }
    /// <summary>Raw value: text / HTML / "1"|"0" / option value(s) comma-separated.</summary>
    public string? Value { get; set; }
    /// <summary>Human value: Yes/No, or the select option label(s).</summary>
    public string? Display { get; set; }
    /// <summary>Upload slots: the file URL (null when hidden by component security).</summary>
    public string? Url { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
}

public class CmsComponentEntryPublicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Alias { get; set; }
    public string? H1Tag { get; set; }
    public string? SummaryHeading { get; set; }
    public string? BodyHeading { get; set; }
    public string? Slug { get; set; }
    public string? Subtitle { get; set; }
    public string? CategoryName { get; set; }
    public string? CategorySlug { get; set; }
    public List<CmsComponentCategoryPublicDto> Categories { get; set; } = new();
    public DateTime? Date { get; set; }
    public DateTime? Date2 { get; set; }
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }
    public string? DocumentUrl { get; set; }
    public string? Summary { get; set; }
    public string? Body { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool AltYn { get; set; }
    public string? Alt1 { get; set; }
    public string? Alt2 { get; set; }
    public string? Alt3 { get; set; }
    public string? Alt4 { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool IsFeatured { get; set; }
    public List<CmsLinkRefDto> Products { get; set; } = new();
    /// <summary>Set on the single-entry (detail) response only.</summary>
    public StorefrontSeoDto? Seo { get; set; }
    /// <summary>The component takes visitor comments (detail response only).</summary>
    public bool CommentsEnabled { get; set; }

    public Guid? ParentEntryId { get; set; }
    // PHP has_address / has_latlong (null when the component doesn't use them).
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    /// <summary>PHP has_hours: the week (empty when the component doesn't use hours).</summary>
    public List<CmsHoursDto> Hours { get; set; } = new();
    public string? HoursTimezone { get; set; }
    public List<CmsPublicExtraFieldDto> ExtraFields { get; set; } = new();
    /// <summary>Live entries of related components (PHP Component Relations), in their saved order.</summary>
    public List<CmsRelatedEntryDto> Related { get; set; } = new();

    /// <summary>Component security "All entries": the visitor failed the check; content is withheld.</summary>
    public bool AccessDenied { get; set; }
    /// <summary>Component security "Images/Files only": image, document and upload URLs are withheld.</summary>
    public bool FilesRestricted { get; set; }
    public string? DeniedMessage { get; set; }

    public static CmsComponentEntryPublicDto From(CMSComponentEntry e) => new()
    {
        Id = e.Id,
        Name = e.Name,
        Alias = e.Alias,
        H1Tag = e.H1Tag,
        SummaryHeading = e.SummaryHeading,
        BodyHeading = e.BodyHeading,
        Slug = e.Slug,
        Subtitle = e.Subtitle,
        CategoryName = e.Category?.Name,
        CategorySlug = e.Category?.Slug,
        Categories = e.ComponentCategories.Where(c => c.Category != null && c.Category.IsActive)
            .OrderBy(c => c.SortInEntry).ThenBy(c => c.Category!.DisplayOrder).ThenBy(c => c.Category!.Name)
            .Select(c => new CmsComponentCategoryPublicDto(c.CategoryId, c.Category!.Name, c.Category.Slug, c.Category.Summary)).ToList(),
        Date = e.Date,
        Date2 = e.Date2,
        VideoUrl = e.VideoUrl,
        ImageUrl = e.ImageMedia?.Url,
        ImageAlt = e.ImageAlt,
        Image2Url = e.Image2Media?.Url,
        Image2Alt = e.Image2Alt,
        Url = e.Url,
        UrlLabel = e.UrlLabel,
        UrlTarget = e.UrlTarget,
        DocumentUrl = e.DocumentMedia?.Url,
        Summary = e.Summary,
        Body = e.Body,
        Email = e.Email,
        Phone = e.Phone,
        AltYn = e.AltYn,
        Alt1 = e.Alt1,
        Alt2 = e.Alt2,
        Alt3 = e.Alt3,
        Alt4 = e.Alt4,
        Tags = (e.Tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        IsFeatured = e.IsFeatured,
        Products = e.Products.Where(p => p.Product != null && p.Product.IsPublished).OrderBy(p => p.DisplayOrder)
            .Select(p => new CmsLinkRefDto { Id = p.ProductId, Name = p.Product!.Name, Slug = p.Product.Slug, Sku = p.Product.Sku }).ToList(),
        ParentEntryId = e.ParentEntryId,
    };
}

/// <summary>Builds storefront entry DTOs: component-driven extras (address, hours, extra fields, relations) + security.</summary>
internal static class CmsPublicEntries
{
    public static IQueryable<CMSComponentEntry> WithPublicDetails(this IQueryable<CMSComponentEntry> q) => q
        .Include(e => e.Category)
        .Include(e => e.ComponentCategories).ThenInclude(c => c.Category)
        .Include(e => e.ImageMedia).Include(e => e.Image2Media).Include(e => e.DocumentMedia)
        .Include(e => e.Products).ThenInclude(p => p.Product)
        .Include(e => e.Relations).ThenInclude(r => r.RelatedEntry).ThenInclude(r => r!.Component)
        .AsSplitQuery();

    public static async Task<List<CmsComponentEntryPublicDto>> BuildAsync(
        IApplicationDbContext db, CMSComponent component, IReadOnlyList<CMSComponentEntry> entries,
        IReadOnlyDictionary<string, string>? cookies, DateTime now, CancellationToken ct)
    {
        var fields = CmsComponentFields.Parse(component.FieldsJson).Where(f => f.Enabled).Select(f => f.Key).ToHashSet();
        var extras = CmsExtraFields.Parse(component.ExtraFieldsJson, CmsExtraFields.EntryCatalog).Where(x => x.Enabled).ToList();
        var values = entries.ToDictionary(e => e.Id, e => CmsExtraFields.ParseValues(e.ExtraJson));
        var media = extras.Any(x => x.Type == CmsExtraFields.Upload)
            ? await CmsExtraFields.LoadUploadsAsync(db, values.Values, ct)
            : new Dictionary<Guid, CmsUploadRefDto>();

        var passes = CmsComponentSecurity.Passes(component, cookies);
        var message = string.IsNullOrWhiteSpace(component.SecurityDeniedMessage) ? CmsComponentSecurity.DefaultMessage : component.SecurityDeniedMessage;

        var result = new List<CmsComponentEntryPublicDto>(entries.Count);
        foreach (var e in entries)
        {
            var dto = CmsComponentEntryPublicDto.From(e);
            if (fields.Contains("address"))
            {
                dto.Address1 = e.Address1; dto.Address2 = e.Address2; dto.City = e.City; dto.State = e.State; dto.Zip = e.Zip;
            }
            if (fields.Contains("latLong")) { dto.Latitude = e.Latitude; dto.Longitude = e.Longitude; }
            if (fields.Contains("hours") && e.HoursJson is not null)
            {
                dto.Hours = CmsHours.Parse(e.HoursJson);
                dto.HoursTimezone = component.HoursTimezone;
            }

            var v = values[e.Id];
            dto.ExtraFields.AddRange(CmsExtraFields.ToPublic(extras, v, media));

            dto.Related = e.Relations
                .Where(r => r.RelatedEntry is { IsActive: true, Deleted: false } re && re.Component is { IsActive: true }
                    && (re.ActiveAtUtc == null || re.ActiveAtUtc <= now) && (re.ExpireAtUtc == null || re.ExpireAtUtc > now))
                .OrderBy(r => r.DisplayOrder).ThenBy(r => r.RelatedEntry!.Name)
                .Select(r => new CmsRelatedEntryDto
                {
                    Id = r.RelatedEntryId, ComponentId = r.RelatedEntry!.ComponentId, ComponentAlias = r.RelatedEntry.Component!.Alias, ComponentName = r.RelatedEntry.Component.Name,
                    Name = r.RelatedEntry.Name, Slug = r.RelatedEntry.Slug, DisplayOrder = r.DisplayOrder,
                }).ToList();

            if (!passes) ApplySecurity(dto, component.SecurityLevel, message);
            result.Add(dto);
        }
        return result;
    }

    /// <summary>
    /// Component Relations on a detail page: loads each linked entry's content so the page can show it, not just its
    /// name. The linked entry's own component security applies; entries it withholds entirely are left out.
    /// </summary>
    public static async Task FillRelatedAsync(
        IApplicationDbContext db, CmsComponentEntryPublicDto dto, IReadOnlyDictionary<string, string>? cookies, DateTime now, CancellationToken ct)
    {
        if (dto.Related.Count == 0) return;

        var ids = dto.Related.Select(r => r.Id).ToList();
        var rows = await db.CMSComponentEntries.AsNoTracking().Include(e => e.Component).WithPublicDetails()
            .Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        var built = new Dictionary<Guid, CmsComponentEntryPublicDto>();
        foreach (var g in rows.GroupBy(e => e.ComponentId))
            foreach (var x in await BuildAsync(db, g.First().Component!, g.ToList(), cookies, now, ct))
                if (!x.AccessDenied) built[x.Id] = x;

        dto.Related = dto.Related.Where(r => built.ContainsKey(r.Id)).ToList();
        foreach (var r in dto.Related) r.Entry = built[r.Id];
    }

    /// <summary>PHP security levels: 1 = whole entry withheld (identity fields stay), 2 = only images/files withheld.</summary>
    private static void ApplySecurity(CmsComponentEntryPublicDto d, int level, string message)
    {
        d.DeniedMessage = message;
        d.FilesRestricted = true;
        d.ImageUrl = null; d.Image2Url = null; d.DocumentUrl = null;
        foreach (var x in d.ExtraFields.Where(x => x.Type == CmsExtraFields.Upload)) x.Url = null;
        if (level != CmsComponentSecurity.AllEntries) return;

        d.AccessDenied = true;
        d.Summary = null; d.Body = null; d.VideoUrl = null; d.Url = null; d.UrlLabel = null;
        d.Email = null; d.Phone = null; d.Alt1 = null; d.Alt2 = null; d.Alt3 = null; d.Alt4 = null;
        d.Address1 = null; d.Address2 = null; d.City = null; d.State = null; d.Zip = null; d.Latitude = null; d.Longitude = null;
        d.Hours = new(); d.ExtraFields = new(); d.Products = new(); d.Related = new();
    }
}

/// <summary>
/// Storefront: live entries of an active component. Optional filters: component category slug, featured only,
/// CMS page slug (entries attached to that page, in page order), catalog category id (Category Banners),
/// catalog product id (entries linked to that product on Catalog Assn.),
/// parent entry (sub-component entries of one parent entry).
/// </summary>
public record GetPublicCmsComponentEntriesQuery(
    string Alias,
    string? CategorySlug = null,
    bool? FeaturedOnly = null,
    string? PageSlug = null,
    Guid? ProductCategoryId = null,
    int Limit = 50,
    string? OrderBy = null,
    bool? OrderDescending = null,
    Guid? ParentEntryId = null,
    Guid? ProductId = null) : IRequest<IReadOnlyList<CmsComponentEntryPublicDto>>;

public class GetPublicCmsComponentEntriesQueryHandler : IRequestHandler<GetPublicCmsComponentEntriesQuery, IReadOnlyList<CmsComponentEntryPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IRequestCookies _cookies;

    public GetPublicCmsComponentEntriesQueryHandler(IApplicationDbContext db, IDateTimeProvider clock, IRequestCookies cookies)
    {
        _db = db;
        _clock = clock;
        _cookies = cookies;
    }

    public async Task<IReadOnlyList<CmsComponentEntryPublicDto>> Handle(GetPublicCmsComponentEntriesQuery r, CancellationToken ct)
    {
        var component = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(c => c.Alias == r.Alias && c.IsActive, ct);
        if (component is null) return Array.Empty<CmsComponentEntryPublicDto>();

        var now = _clock.UtcNow;
        var q = _db.CMSComponentEntries.AsNoTracking().WithPublicDetails()
            .Where(e => e.ComponentId == component.Id && e.IsActive
                && (e.ActiveAtUtc == null || e.ActiveAtUtc <= now)
                && (e.ExpireAtUtc == null || e.ExpireAtUtc > now)
                && (e.CategoryId == null || e.Category!.IsActive));

        // An entry can sit in several categories (PHP components_relations); match any of them.
        if (!string.IsNullOrWhiteSpace(r.CategorySlug)) q = q.Where(e => e.ComponentCategories.Any(c => c.Category!.Slug == r.CategorySlug && c.Category.IsActive));
        if (r.FeaturedOnly == true) q = q.Where(e => e.IsFeatured);
        if (r.ProductCategoryId.HasValue) q = q.Where(e => e.ProductCategories.Any(c => c.CategoryId == r.ProductCategoryId));
        if (r.ProductId.HasValue) q = q.Where(e => e.Products.Any(p => p.ProductId == r.ProductId));
        if (r.ParentEntryId.HasValue) q = q.Where(e => e.ParentEntryId == r.ParentEntryId);

        IOrderedQueryable<CMSComponentEntry> ordered;
        if (!string.IsNullOrWhiteSpace(r.PageSlug))
        {
            var slug = r.PageSlug.Trim();
            ordered = q.Where(e => e.Pages.Any(p => p.Page!.Slug == slug))
                .OrderBy(e => e.Pages.Where(p => p.Page!.Slug == slug).Select(p => p.DisplayOrder).FirstOrDefault());
        }
        else if (!string.IsNullOrWhiteSpace(r.CategorySlug) && component.SortByCategory == CmsCategorySort.EntriesByCategory)
        {
            // Category Sort = "Sort entries by category": the category's own entry order (PHP category-sort).
            var cslug = r.CategorySlug;
            ordered = q.OrderBy(e => e.ComponentCategories.Where(c => c.Category!.Slug == cslug).Select(c => c.SortInCategory).FirstOrDefault())
                .ThenBy(e => e.DisplayOrder);
        }
        else
        {
            ordered = q.OrderEntries(string.IsNullOrWhiteSpace(r.OrderBy) ? component.OrderBy : r.OrderBy, r.OrderDescending ?? component.OrderDescending);
        }

        var rows = await ordered.Take(Math.Clamp(r.Limit, 1, 500)).ToListAsync(ct);
        return await CmsPublicEntries.BuildAsync(_db, component, rows, _cookies.All, now, ct);
    }
}
