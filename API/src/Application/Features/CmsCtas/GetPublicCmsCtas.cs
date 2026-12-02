using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

public class CmsCtaPublicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Body { get; set; }
    public string? Url { get; set; }
    public string? UrlLabel { get; set; }
    public string? UrlTarget { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? CssClass { get; set; }
    public string? Location { get; set; }
}

/// <summary>
/// Storefront: active, in-window CTAs. With <c>PageSlug</c> only those on that page (in page order);
/// optional <c>Location</c> narrows to one placement.
/// </summary>
public record GetPublicCmsCtasQuery(string? PageSlug = null, string? Location = null) : IRequest<IReadOnlyList<CmsCtaPublicDto>>;

public class GetPublicCmsCtasQueryHandler : IRequestHandler<GetPublicCmsCtasQuery, IReadOnlyList<CmsCtaPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicCmsCtasQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CmsCtaPublicDto>> Handle(GetPublicCmsCtasQuery request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var q = _db.CMSCtas.AsNoTracking()
            .Where(c => c.IsActive
                && (c.ActiveAtUtc == null || c.ActiveAtUtc <= now)
                && (c.ExpireAtUtc == null || c.ExpireAtUtc > now));

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            var loc = request.Location.Trim();
            q = q.Where(c => c.Location == loc);
        }

        IOrderedQueryable<CMSCta> ordered;
        if (!string.IsNullOrWhiteSpace(request.PageSlug))
        {
            var slug = request.PageSlug.Trim();
            ordered = q.Where(c => c.Pages.Any(p => p.Page!.Slug == slug))
                .OrderBy(c => c.Pages.Where(p => p.Page!.Slug == slug).Select(p => p.DisplayOrder).FirstOrDefault());
        }
        else
        {
            ordered = q.OrderBy(c => c.DisplayOrder);
        }

        return await ordered.Select(c => new CmsCtaPublicDto
        {
            Id = c.Id,
            Name = c.Name,
            Title = c.Title,
            Body = c.Body,
            Url = c.Url,
            UrlLabel = c.UrlLabel,
            UrlTarget = c.UrlTarget,
            ImageUrl = c.ImageMedia != null ? c.ImageMedia.Url : null,
            ImageAlt = c.ImageAlt,
            Image2Url = c.Image2Media != null ? c.Image2Media.Url : null,
            Image2Alt = c.Image2Alt,
            CssClass = c.CssClass,
            Location = c.Location,
        }).Take(100).ToListAsync(ct);
    }
}
