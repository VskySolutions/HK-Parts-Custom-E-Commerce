using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>
/// Storefront: one live entry of an active component by its slug, e.g. a Media Center article
/// (PHP <c>DefaultController::buildMediaDetail</c>). Inactive, out-of-window or unknown entries are a 404.
/// </summary>
public record GetPublicCmsComponentEntryQuery(string Alias, string Slug) : IRequest<CmsComponentEntryPublicDto>;

public class GetPublicCmsComponentEntryQueryHandler : IRequestHandler<GetPublicCmsComponentEntryQuery, CmsComponentEntryPublicDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicCmsComponentEntryQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<CmsComponentEntryPublicDto> Handle(GetPublicCmsComponentEntryQuery r, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var slug = (r.Slug ?? string.Empty).Trim();
        var entry = await _db.CMSComponentEntries.AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.ImageMedia).Include(e => e.Image2Media).Include(e => e.DocumentMedia)
            .Include(e => e.Products).ThenInclude(p => p.Product)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Component!.Alias == r.Alias && e.Component.IsActive
                && e.Slug == slug && e.IsActive
                && (e.ActiveAtUtc == null || e.ActiveAtUtc <= now)
                && (e.ExpireAtUtc == null || e.ExpireAtUtc > now), ct)
            ?? throw new NotFoundException(nameof(CMSComponentEntry), slug);
        return CmsComponentEntryPublicDto.From(entry);
    }
}

public record CmsComponentCategoryPublicDto(Guid Id, string Name, string? Slug, string? Summary);

/// <summary>Storefront: active categories of a component in order (PHP media left nav).</summary>
public record GetPublicCmsComponentCategoriesQuery(string Alias) : IRequest<IReadOnlyList<CmsComponentCategoryPublicDto>>;

public class GetPublicCmsComponentCategoriesQueryHandler
    : IRequestHandler<GetPublicCmsComponentCategoriesQuery, IReadOnlyList<CmsComponentCategoryPublicDto>>
{
    private readonly IApplicationDbContext _db;
    public GetPublicCmsComponentCategoriesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsComponentCategoryPublicDto>> Handle(GetPublicCmsComponentCategoriesQuery r, CancellationToken ct)
        => await _db.CMSComponentCategories.AsNoTracking()
            .Where(c => c.Component!.Alias == r.Alias && c.Component.IsActive && c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CmsComponentCategoryPublicDto(c.Id, c.Name, c.Slug, c.Summary))
            .ToListAsync(ct);
}
