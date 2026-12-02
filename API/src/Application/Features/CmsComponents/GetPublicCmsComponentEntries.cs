using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public class CmsComponentEntryPublicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Subtitle { get; set; }
    public string? CategoryName { get; set; }
    public string? CategorySlug { get; set; }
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

    public static CmsComponentEntryPublicDto From(CMSComponentEntry e) => new()
    {
        Id = e.Id,
        Name = e.Name,
        Slug = e.Slug,
        Subtitle = e.Subtitle,
        CategoryName = e.Category?.Name,
        CategorySlug = e.Category?.Slug,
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
    };
}

/// <summary>
/// Storefront: live entries of an active component. Optional filters: component category slug, featured only,
/// CMS page slug (entries attached to that page, in page order), catalog category id (Category Banners).
/// </summary>
public record GetPublicCmsComponentEntriesQuery(
    string Alias,
    string? CategorySlug = null,
    bool? FeaturedOnly = null,
    string? PageSlug = null,
    Guid? ProductCategoryId = null,
    int Limit = 50,
    string? OrderBy = null,
    bool? OrderDescending = null) : IRequest<IReadOnlyList<CmsComponentEntryPublicDto>>;

public class GetPublicCmsComponentEntriesQueryHandler : IRequestHandler<GetPublicCmsComponentEntriesQuery, IReadOnlyList<CmsComponentEntryPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicCmsComponentEntriesQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CmsComponentEntryPublicDto>> Handle(GetPublicCmsComponentEntriesQuery r, CancellationToken ct)
    {
        var component = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(c => c.Alias == r.Alias && c.IsActive, ct);
        if (component is null) return Array.Empty<CmsComponentEntryPublicDto>();

        var now = _clock.UtcNow;
        var q = _db.CMSComponentEntries.AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.ImageMedia).Include(e => e.Image2Media).Include(e => e.DocumentMedia)
            .Include(e => e.Products).ThenInclude(p => p.Product)
            .AsSplitQuery()
            .Where(e => e.ComponentId == component.Id && e.IsActive
                && (e.ActiveAtUtc == null || e.ActiveAtUtc <= now)
                && (e.ExpireAtUtc == null || e.ExpireAtUtc > now)
                && (e.CategoryId == null || e.Category!.IsActive));

        if (!string.IsNullOrWhiteSpace(r.CategorySlug)) q = q.Where(e => e.Category != null && e.Category.Slug == r.CategorySlug);
        if (r.FeaturedOnly == true) q = q.Where(e => e.IsFeatured);
        if (r.ProductCategoryId.HasValue) q = q.Where(e => e.ProductCategories.Any(c => c.CategoryId == r.ProductCategoryId));

        IOrderedQueryable<CMSComponentEntry> ordered;
        if (!string.IsNullOrWhiteSpace(r.PageSlug))
        {
            var slug = r.PageSlug.Trim();
            ordered = q.Where(e => e.Pages.Any(p => p.Page!.Slug == slug))
                .OrderBy(e => e.Pages.Where(p => p.Page!.Slug == slug).Select(p => p.DisplayOrder).FirstOrDefault());
        }
        else
        {
            ordered = q.OrderEntries(string.IsNullOrWhiteSpace(r.OrderBy) ? component.OrderBy : r.OrderBy, r.OrderDescending ?? component.OrderDescending);
        }

        var rows = await ordered.Take(Math.Clamp(r.Limit, 1, 500)).ToListAsync(ct);
        return rows.Select(CmsComponentEntryPublicDto.From).ToList();
    }
}
