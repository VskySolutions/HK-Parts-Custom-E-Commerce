using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

// Layout → Overlay Manager (PHP overlay-manager package): popup campaigns, their overlays and view /
// conversion counters.

public static class OverlayOptions
{
    public static readonly string[] CampaignTypes = { "newsletter", "age-verify", "promotion", "top-banner", "custom" };
    public static readonly string[] DelayTypes =
        { "none", "seconds", "pages", "both", "trigger", "trigger_hover", "scroll", "inactivity", "sequence", "sequence_delay", "exit" };

    /// <summary>PHP templates per campaign type (resources/views/overlays/{type}/{template}.blade.php).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> TemplatesByType = new Dictionary<string, string[]>
    {
        ["newsletter"] = new[] { "newsletter-corner", "emailz-direct-newsletter" },
        ["age-verify"] = new[] { "age-verify", "age-check" },
        ["promotion"] = new[] { "promotional-ad", "promotional-corner-ad", "promotional-exit-survey" },
        ["top-banner"] = new[] { "banner" },
        ["custom"] = new[] { "custom" },
    };
    /// <summary>A PHP template, or a bare campaign type (rows saved before templates were split by type).</summary>
    public static bool IsKnownTemplate(string? template)
        => !string.IsNullOrWhiteSpace(template)
           && (CampaignTypes.Contains(template) || TemplatesByType.Values.Any(v => v.Contains(template)));

    public static readonly string[] Screens = { "desktop_mobile", "desktop", "mobile" };

    /// <summary>One path per line (or comma separated); a trailing '*' matches a prefix.</summary>
    public static List<string> ParseUrls(string? value)
        => (value ?? string.Empty).Split(new[] { '\n', '\r', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

    public static bool MatchesAny(string path, IEnumerable<string> patterns)
    {
        var p = NormalisePath(path);
        foreach (var raw in patterns)
        {
            var pattern = NormalisePath(raw);
            if (pattern.EndsWith('*'))
            {
                if (p.StartsWith(pattern.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)) return true;
            }
            else if (string.Equals(p, pattern, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static string NormalisePath(string value)
    {
        var v = value.Trim();
        if (Uri.TryCreate(v, UriKind.Absolute, out var abs)) v = abs.AbsolutePath;
        var q = v.IndexOfAny(new[] { '?', '#' });
        if (q >= 0) v = v[..q];
        if (!v.StartsWith('/')) v = "/" + v;
        return v.Length > 1 ? v.TrimEnd('/') : v;
    }
}

public class OverlayCampaignPageRefDto
{
    public Guid PageId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

public class OverlayCampaignDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "custom";
    public int CookieLifeDays { get; set; }
    public string DelayType { get; set; } = "none";
    public int DelaySeconds { get; set; }
    public int DelayPageViews { get; set; }
    public string? Sequence { get; set; }
    public bool LoginRequired { get; set; }
    public int Targeting { get; set; }
    public string? ActiveFlag { get; set; }
    public string? UrlWhitelist { get; set; }
    public string? UrlBlacklist { get; set; }
    public DateTime ActiveAtUtc { get; set; }
    public DateTime? ExpireAtUtc { get; set; }
    public bool IsActive { get; set; }
    public int OverlayCount { get; set; }
    public int Views { get; set; }
    public int Conversions { get; set; }
    public List<OverlayCampaignPageRefDto> Pages { get; set; } = new();

    public static OverlayCampaignDto From(OverlayCampaign c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Type = c.Type,
        CookieLifeDays = c.CookieLifeDays,
        DelayType = c.DelayType,
        DelaySeconds = c.DelaySeconds,
        DelayPageViews = c.DelayPageViews,
        Sequence = c.Sequence,
        LoginRequired = c.LoginRequired,
        Targeting = c.Targeting,
        ActiveFlag = c.ActiveFlag,
        UrlWhitelist = c.UrlWhitelist,
        UrlBlacklist = c.UrlBlacklist,
        ActiveAtUtc = c.ActiveAtUtc,
        ExpireAtUtc = c.ExpireAtUtc,
        IsActive = c.IsActive,
        OverlayCount = c.Overlays.Count,
        Views = c.Overlays.Sum(o => o.Views),
        Conversions = c.Overlays.Sum(o => o.Conversions),
        Pages = c.Pages.Where(p => p.Page != null).OrderBy(p => p.Page!.Title)
            .Select(p => new OverlayCampaignPageRefDto { PageId = p.PageId, Title = p.Page!.Title, Slug = p.Page.Slug }).ToList(),
    };
}

public class OverlayDto
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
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
    public Guid? BackgroundImageMediaId { get; set; }
    public string? BackgroundImageUrl { get; set; }
    public Guid? MainImageMediaId { get; set; }
    public string? MainImageUrl { get; set; }
    public int Views { get; set; }
    public int Conversions { get; set; }
    public bool IsActive { get; set; }

    public static OverlayDto From(Overlay o) => new()
    {
        Id = o.Id,
        CampaignId = o.CampaignId,
        Name = o.Name,
        Template = o.Template,
        CloseShow = o.CloseShow,
        CloseOffClick = o.CloseOffClick,
        CloseLinkText = o.CloseLinkText,
        Trigger = o.Trigger,
        ScrollTo = o.ScrollTo,
        ClickTracking = o.ClickTracking,
        Screens = o.Screens,
        AgeRestriction = o.AgeRestriction,
        BannerHeight = o.BannerHeight,
        MaskColor = o.MaskColor,
        BodyColor = o.BodyColor,
        BodyBorder = o.BodyBorder,
        BodyBorderRadius = o.BodyBorderRadius,
        BodyMaxWidth = o.BodyMaxWidth,
        BodyTextColor = o.BodyTextColor,
        BodyHeadersColor = o.BodyHeadersColor,
        BodyLinkColor = o.BodyLinkColor,
        Styles = o.Styles,
        Url = o.Url,
        CssClass = o.CssClass,
        Body = o.Body,
        BackgroundImageMediaId = o.BackgroundImageMediaId,
        BackgroundImageUrl = o.BackgroundImageMedia?.Url,
        MainImageMediaId = o.MainImageMediaId,
        MainImageUrl = o.MainImageMedia?.Url,
        Views = o.Views,
        Conversions = o.Conversions,
        IsActive = o.IsActive,
    };
}

internal static class OverlayQuery
{
    public static IQueryable<OverlayCampaign> WithDetails(this IQueryable<OverlayCampaign> q)
        => q.Include(c => c.Overlays).Include(c => c.Pages).ThenInclude(p => p.Page).AsSplitQuery();

    public static IQueryable<Overlay> WithMedia(this IQueryable<Overlay> q)
        => q.Include(o => o.BackgroundImageMedia).Include(o => o.MainImageMedia);
}

