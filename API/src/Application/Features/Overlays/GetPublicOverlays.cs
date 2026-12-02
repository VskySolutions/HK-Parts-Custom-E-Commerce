using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public class OverlayPublicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Template { get; set; } = "custom";
    public bool CloseShow { get; set; }
    public bool CloseOffClick { get; set; }
    public string? CloseLinkText { get; set; }
    public string? Trigger { get; set; }
    public string? ScrollTo { get; set; }
    public string? ClickTracking { get; set; }
    public string Screens { get; set; } = "desktop_mobile";
    public int? AgeRestriction { get; set; }
    public string? BannerHeight { get; set; }
    public string? MaskColor { get; set; }
    public string? BodyColor { get; set; }
    public string? BodyBorder { get; set; }
    public string? BodyBorderRadius { get; set; }
    public string? BodyMaxWidth { get; set; }
    public string? BodyTextColor { get; set; }
    public string? BodyHeadersColor { get; set; }
    public string? BodyLinkColor { get; set; }
    public string? Styles { get; set; }
    public string? Url { get; set; }
    public string? CssClass { get; set; }
    public string? Body { get; set; }
    public string? BackgroundImageUrl { get; set; }
    public string? MainImageUrl { get; set; }
}

public class OverlayCampaignPublicDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "custom";
    public int CookieLifeDays { get; set; }
    public string DelayType { get; set; } = "none";
    public int DelaySeconds { get; set; }
    public int DelayPageViews { get; set; }
    public List<int> Sequence { get; set; } = new();
    public List<OverlayPublicDto> Overlays { get; set; } = new();
}

/// <summary>
/// Storefront: campaigns (with their active overlays) that apply to the current page. Server-side rules:
/// active + in window; login-required campaigns only for signed-in shoppers; blacklist always wins; then
/// global, by page (slug or whitelisted path) or by template flag. Cookie, delay, sequence and screen
/// rules are applied by the client.
/// </summary>
public record GetPublicOverlaysQuery(string? Path = null, string? PageSlug = null, string? Flags = null, bool LoggedIn = false)
    : IRequest<IReadOnlyList<OverlayCampaignPublicDto>>;

public class GetPublicOverlaysQueryHandler : IRequestHandler<GetPublicOverlaysQuery, IReadOnlyList<OverlayCampaignPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicOverlaysQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<OverlayCampaignPublicDto>> Handle(GetPublicOverlaysQuery r, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var campaigns = await _db.OverlayCampaigns.AsNoTracking()
            .Include(c => c.Pages).ThenInclude(p => p.Page)
            .Include(c => c.Overlays.Where(o => o.IsActive)).ThenInclude(o => o.BackgroundImageMedia)
            .Include(c => c.Overlays.Where(o => o.IsActive)).ThenInclude(o => o.MainImageMedia)
            .AsSplitQuery()
            .Where(c => c.IsActive && c.ActiveAtUtc <= now && (c.ExpireAtUtc == null || c.ExpireAtUtc > now))
            .Where(c => !c.LoginRequired || r.LoggedIn)
            .ToListAsync(ct);

        var path = r.Path ?? "/";
        var flags = (r.Flags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var result = new List<OverlayCampaignPublicDto>();
        foreach (var c in campaigns.Where(c => c.Overlays.Count > 0))
        {
            if (OverlayOptions.MatchesAny(path, OverlayOptions.ParseUrls(c.UrlBlacklist))) continue;

            var applies = c.Targeting switch
            {
                1 => true,
                2 => c.ActiveFlag is not null && flags.Contains(c.ActiveFlag, StringComparer.OrdinalIgnoreCase),
                _ => (!string.IsNullOrWhiteSpace(r.PageSlug) && c.Pages.Any(p => p.Page != null && string.Equals(p.Page.Slug, r.PageSlug, StringComparison.OrdinalIgnoreCase)))
                     || OverlayOptions.MatchesAny(path, OverlayOptions.ParseUrls(c.UrlWhitelist)),
            };
            if (!applies) continue;

            result.Add(new OverlayCampaignPublicDto
            {
                Id = c.Id,
                Type = c.Type,
                CookieLifeDays = c.CookieLifeDays,
                DelayType = c.DelayType,
                DelaySeconds = c.DelaySeconds,
                DelayPageViews = c.DelayPageViews,
                Sequence = (c.Sequence ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.TryParse(s, out var n) ? n : 0).Where(n => n > 0).ToList(),
                Overlays = c.Overlays.OrderBy(o => o.CreatedOnUtc).Select(o => new OverlayPublicDto
                {
                    Id = o.Id, Name = o.Name, Template = o.Template, CloseShow = o.CloseShow, CloseOffClick = o.CloseOffClick,
                    CloseLinkText = o.CloseLinkText, Trigger = o.Trigger, ScrollTo = o.ScrollTo, ClickTracking = o.ClickTracking,
                    Screens = o.Screens, AgeRestriction = o.AgeRestriction, BannerHeight = o.BannerHeight,
                    MaskColor = o.MaskColor, BodyColor = o.BodyColor, BodyBorder = o.BodyBorder, BodyBorderRadius = o.BodyBorderRadius,
                    BodyMaxWidth = o.BodyMaxWidth, BodyTextColor = o.BodyTextColor, BodyHeadersColor = o.BodyHeadersColor,
                    BodyLinkColor = o.BodyLinkColor, Styles = o.Styles, Url = o.Url, CssClass = o.CssClass, Body = o.Body,
                    BackgroundImageUrl = o.BackgroundImageMedia?.Url, MainImageUrl = o.MainImageMedia?.Url,
                }).ToList(),
            });
        }
        return result;
    }
}

