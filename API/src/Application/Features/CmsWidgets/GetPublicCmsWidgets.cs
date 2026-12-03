using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

public class CmsWidgetPublicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Template { get; set; }
    public string? ComponentAlias { get; set; }
    /// <summary>after_content | upper_body | middle_body | lower_body (see <see cref="CmsWidgetLocations"/>).</summary>
    public string Location { get; set; } = CmsWidgetLocations.AfterContent;
    public string? Heading { get; set; }
    public string? Summary { get; set; }
    public string? Body { get; set; }
    public string? CssClass { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public string? Embed { get; set; }
    public string? Styles { get; set; }
    public string? Scripts { get; set; }
    public IReadOnlyList<CmsComponentEntryPublicDto> Entries { get; set; } = Array.Empty<CmsComponentEntryPublicDto>();
}

/// <summary>
/// Storefront: active widgets placed on a CMS page (in page order), each with its component's live entries.
/// When the component uses the "pages" field, only entries attached to this page are included (PHP
/// page-related widgets); otherwise all entries. Per-page heading/summary/class override the widget's own.
/// </summary>
public record GetPublicCmsWidgetsQuery(string PageSlug) : IRequest<IReadOnlyList<CmsWidgetPublicDto>>;

public class GetPublicCmsWidgetsQueryHandler : IRequestHandler<GetPublicCmsWidgetsQuery, IReadOnlyList<CmsWidgetPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public GetPublicCmsWidgetsQueryHandler(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<IReadOnlyList<CmsWidgetPublicDto>> Handle(GetPublicCmsWidgetsQuery request, CancellationToken ct)
    {
        var slug = (request.PageSlug ?? string.Empty).Trim();
        if (slug.Length == 0) return Array.Empty<CmsWidgetPublicDto>();

        var links = await _db.CMSWidgetPages.AsNoTracking()
            .Include(p => p.Widget!).ThenInclude(w => w.Component)
            .Include(p => p.Widget!).ThenInclude(w => w.ImageMedia)
            .Include(p => p.Widget!).ThenInclude(w => w.Image2Media)
            .Where(p => p.Page!.Slug == slug && p.Widget!.IsActive)
            .OrderBy(p => p.DisplayOrder)
            .AsSplitQuery()
            .ToListAsync(ct);

        var result = new List<CmsWidgetPublicDto>();
        foreach (var link in links)
        {
            var w = link.Widget!;
            IReadOnlyList<CmsComponentEntryPublicDto> entries = Array.Empty<CmsComponentEntryPublicDto>();
            if (w.Component is { IsActive: true } comp)
            {
                var pageScoped = CmsComponentFields.Parse(comp.FieldsJson).Any(f => f.Key == "pages" && f.Enabled);
                entries = await _mediator.Send(new GetPublicCmsComponentEntriesQuery(
                    comp.Alias,
                    FeaturedOnly: w.FeaturedOnly ? true : null,
                    PageSlug: pageScoped ? slug : null,
                    Limit: w.Limit,
                    OrderBy: w.OrderBy,
                    OrderDescending: string.IsNullOrEmpty(w.OrderBy) ? null : w.OrderDescending), ct);
            }

            result.Add(new CmsWidgetPublicDto
            {
                Id = w.Id,
                Name = w.Name,
                Template = w.Template,
                ComponentAlias = w.Component?.Alias,
                Location = link.Location,
                Heading = link.Heading ?? w.Title ?? w.Name,
                Summary = link.Summary ?? w.Summary,
                Body = w.Body,
                CssClass = string.Join(' ', new[] { w.CssClass, link.CssClass }.Where(c => !string.IsNullOrWhiteSpace(c))),
                ImageUrl = w.ImageMedia?.Url,
                ImageAlt = w.ImageAlt,
                Image2Url = w.Image2Media?.Url,
                Image2Alt = w.Image2Alt,
                Embed = w.Embed,
                Styles = w.Styles,
                Scripts = w.Scripts,
                Entries = entries,
            });
        }
        return result;
    }
}

/// <summary>
/// Storefront: the first active widget with this template, outside any CMS page — for spots where the PHP theme
/// included a widget directly (category pages: "testimonials-full-fader", or "features-section" on the All
/// category). Null when there is none.
/// </summary>
public record GetPublicCmsWidgetByTemplateQuery(string Template) : IRequest<CmsWidgetPublicDto?>;

public class GetPublicCmsWidgetByTemplateQueryHandler : IRequestHandler<GetPublicCmsWidgetByTemplateQuery, CmsWidgetPublicDto?>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public GetPublicCmsWidgetByTemplateQueryHandler(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<CmsWidgetPublicDto?> Handle(GetPublicCmsWidgetByTemplateQuery request, CancellationToken ct)
    {
        var template = (request.Template ?? string.Empty).Trim();
        if (template.Length == 0) return null;

        var w = await _db.CMSWidgets.AsNoTracking()
            .Include(x => x.Component).Include(x => x.ImageMedia).Include(x => x.Image2Media)
            .Where(x => x.Template == template && x.IsActive)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .FirstOrDefaultAsync(ct);
        if (w is null) return null;

        IReadOnlyList<CmsComponentEntryPublicDto> entries = Array.Empty<CmsComponentEntryPublicDto>();
        if (w.Component is { IsActive: true } comp)
        {
            entries = await _mediator.Send(new GetPublicCmsComponentEntriesQuery(
                comp.Alias,
                FeaturedOnly: w.FeaturedOnly ? true : null,
                Limit: w.Limit,
                OrderBy: w.OrderBy,
                OrderDescending: string.IsNullOrEmpty(w.OrderBy) ? null : w.OrderDescending), ct);
        }

        return new CmsWidgetPublicDto
        {
            Id = w.Id,
            Name = w.Name,
            Template = w.Template,
            ComponentAlias = w.Component?.Alias,
            Location = "after_content",
            Heading = w.Title ?? w.Name,
            Summary = w.Summary,
            Body = w.Body,
            CssClass = w.CssClass ?? string.Empty,
            ImageUrl = w.ImageMedia?.Url,
            ImageAlt = w.ImageAlt,
            Image2Url = w.Image2Media?.Url,
            Image2Alt = w.Image2Alt,
            Embed = w.Embed,
            Styles = w.Styles,
            Scripts = w.Scripts,
            Entries = entries,
        };
    }
}
