using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// Global settings whose value already has a home elsewhere in the admin, so there is one source of truth:
/// the PHP Social URLs are the Branding page's social links (<see cref="TenantBranding.SocialLinksJson"/>) and
/// PHP "Robots.txt" is the SEO robots.txt body. The Global Settings page shows and saves them through to that
/// home; they are site-wide, so a store cannot override them.
/// </summary>
internal static class GlobalSettingLinks
{
    public const string RobotsCode = "robots";

    /// <summary>PHP global code → key in the Branding social links JSON (PHP spelled Instagram "socail_").</summary>
    public static readonly IReadOnlyDictionary<string, string> Social = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["social_facebook"] = "facebook",
        ["social_twitter"] = "twitter",
        ["social_google"] = "google",
        ["social_youtube"] = "youtube",
        ["socail_instagram"] = "instagram",
        ["social_pinterest"] = "pinterest",
        ["social_linkedin"] = "linkedin",
        ["social_flickr"] = "flickr",
    };

    public static bool IsLinked(string code) => Social.ContainsKey(code) || string.Equals(code, RobotsCode, StringComparison.OrdinalIgnoreCase);

    public static string? LinkedTo(string code)
        => Social.ContainsKey(code) ? "Branding → Contact & social"
            : string.Equals(code, RobotsCode, StringComparison.OrdinalIgnoreCase) ? "SEO → robots.txt"
            : null;

    /// <summary>Replaces the values of linked global settings with the live values from their home.</summary>
    public static async Task OverlayAsync(IApplicationDbContext db, ISettingsService settings, IEnumerable<SystemSettingDto> list, CancellationToken ct)
    {
        var linked = list.Where(d => d.Scope == SystemSettingScopes.Global && IsLinked(d.Code)).ToList();
        if (linked.Count == 0) return;

        var social = ParseSocial(await db.TenantBrandings.AsNoTracking().Select(b => b.SocialLinksJson).FirstOrDefaultAsync(ct));
        var robots = await settings.GetValueAsync(SeoSettingKeys.RobotsTxt, ct);
        foreach (var d in linked)
        {
            d.LinkedTo = LinkedTo(d.Code);
            d.Value = Social.TryGetValue(d.Code, out var key)
                ? (social.TryGetPropertyValue(key, out var v) && v is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : null)
                : robots;
            if (d.StoreId is not null || d.Inherited) d.ReadOnly = true; // site-wide: edit on the "all stores" view
        }
    }

    /// <summary>Writes changed linked values to their home (Branding social links / SEO robots.txt).</summary>
    public static async Task WriteAsync(IApplicationDbContext db, ISettingsService settings, IReadOnlyDictionary<string, string?> changes, CancellationToken ct)
    {
        var socialChanges = changes.Where(c => Social.ContainsKey(c.Key)).ToList();
        if (socialChanges.Count > 0)
        {
            var branding = await db.TenantBrandings.FirstOrDefaultAsync(ct);
            if (branding is null)
            {
                branding = new TenantBranding();
                db.TenantBrandings.Add(branding);
            }
            var json = ParseSocial(branding.SocialLinksJson);
            foreach (var (code, value) in socialChanges)
            {
                var key = Social[code];
                if (string.IsNullOrWhiteSpace(value)) json.Remove(key);
                else json[key] = value.Trim();
            }
            branding.SocialLinksJson = json.Count == 0 ? null : json.ToJsonString();
        }

        if (changes.TryGetValue(RobotsCode, out var robots))
            await settings.SetAsync(SeoSettingKeys.RobotsTxt, string.IsNullOrWhiteSpace(robots) ? null : robots.Trim(), ct);
    }

    private static JsonObject ParseSocial(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new JsonObject();
        try
        {
            return JsonNode.Parse(json) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }
}
