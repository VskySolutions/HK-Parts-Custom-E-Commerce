using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.Seo;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>A page link in the sitemap template, with its live sub-pages (PHP showed three levels).</summary>
public class CmsSitemapPageDto
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public List<CmsSitemapPageDto> Children { get; set; } = new();
}

/// <summary>What the website gets for a page: the page plus its navigation context and rendered attributes.</summary>
public class CmsPublicPageDto : CmsPageDto
{
    /// <summary>Parent page link (breadcrumbs), when the parent is live.</summary>
    public CmsNavPageDto? Parent { get; set; }

    /// <summary>Live sub-pages ("content" template side navigation). For a sub-page: its siblings under the same parent.</summary>
    public List<CmsNavPageDto> SideNavigation { get; set; } = new();

    /// <summary>"sitemap" template only: live top-level pages flagged Display in Sitemap, three levels deep.</summary>
    public List<CmsSitemapPageDto> SitemapPages { get; set; } = new();

    /// <summary>Filled-in page attributes (only when attributes are turned on).</summary>
    public List<CmsPublicExtraFieldDto> ExtraFields { get; set; } = new();
}

/// <summary>Public storefront lookup of a single live CMS page by slug (Published and inside its active/expiry
/// window). Anything else, and soft-deleted pages, are treated as not found.</summary>
public record GetCmsPageBySlugQuery(string Slug) : IRequest<CmsPublicPageDto>;

public class GetCmsPageBySlugQueryHandler : IRequestHandler<GetCmsPageBySlugQuery, CmsPublicPageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly IDateTimeProvider _clock;

    public GetCmsPageBySlugQueryHandler(IApplicationDbContext db, ISettingsService settings, IDateTimeProvider clock)
    {
        _db = db;
        _settings = settings;
        _clock = clock;
    }

    public async Task<CmsPublicPageDto> Handle(GetCmsPageBySlugQuery request, CancellationToken cancellationToken)
    {
        var slug = (request.Slug ?? string.Empty).Trim();
        var now = _clock.UtcNow;
        var live = CmsPageRules.IsLive(now);

        var page = await _db.CMSPages
            .AsNoTracking()
            .WithDetails()
            .Where(live)
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken)
            ?? throw new NotFoundException(nameof(CMSPage), slug);

        var dto = Copy(CmsPageDto.From(page, now));
        dto.Seo = await SeoEntities.GetStorefrontSeoAsync(_db, SeoEntityType.CmsPage, page.Id, cancellationToken);

        // Attributes and tabs only show while switched on in Page attributes (as in PHP).
        var config = await CmsPageAttributeConfig.LoadAsync(_settings, cancellationToken);
        if (!config.HasTabs) dto.Tabs = new();
        else dto.Tabs = dto.Tabs.Where(t => !string.IsNullOrWhiteSpace(t.Body)).ToList();
        if (config.HasAttributes)
        {
            var enabled = config.Fields.Where(f => f.Enabled).ToList();
            var media = enabled.Any(f => f.Type == CmsExtraFields.Upload)
                ? await CmsExtraFields.LoadUploadsAsync(_db, new[] { (IDictionary<string, string?>)dto.Extra }, cancellationToken)
                : new Dictionary<Guid, CmsUploadRefDto>();
            dto.ExtraFields = CmsExtraFields.ToPublic(enabled, dto.Extra, media);
        }
        dto.Extra = new();

        // Navigation context.
        if (page.ParentId is Guid parentId)
        {
            dto.Parent = await _db.CMSPages.AsNoTracking().Where(live).Where(p => p.Id == parentId)
                .Select(p => new CmsNavPageDto { Title = p.MenuText ?? p.Title, Slug = p.Slug })
                .FirstOrDefaultAsync(cancellationToken);
        }
        var navParent = await _db.CMSPages.AnyAsync(p => p.ParentId == page.Id, cancellationToken) ? page.Id : page.ParentId;
        if (navParent is Guid np)
        {
            dto.SideNavigation = await _db.CMSPages.AsNoTracking().Where(live).Where(p => p.ParentId == np)
                .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Title)
                .Select(p => new CmsNavPageDto { Title = p.MenuText ?? p.Title, Slug = p.Slug })
                .ToListAsync(cancellationToken);
        }

        if (dto.Template == "sitemap")
        {
            var all = await _db.CMSPages.AsNoTracking().Where(live).Where(p => p.DisplayInSitemap)
                .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Title)
                .Select(p => new { p.Id, p.ParentId, Title = p.MenuText ?? p.Title, p.Slug })
                .ToListAsync(cancellationToken);
            List<CmsSitemapPageDto> Level(Guid? parent, int depth) => depth > 3
                ? new()
                : all.Where(p => p.ParentId == parent)
                    .Select(p => new CmsSitemapPageDto { Title = p.Title, Slug = p.Slug, Children = Level(p.Id, depth + 1) })
                    .ToList();
            dto.SitemapPages = Level(null, 1);
        }

        return dto;
    }

    private static CmsPublicPageDto Copy(CmsPageDto s)
    {
        var d = new CmsPublicPageDto();
        foreach (var prop in typeof(CmsPageDto).GetProperties().Where(p => p.CanRead && p.CanWrite))
            prop.SetValue(d, prop.GetValue(s));
        // Admin-only values stay off the public payload.
        d.ExtraUploads = new();
        return d;
    }
}
