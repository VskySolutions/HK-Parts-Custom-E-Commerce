using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.CmsPages;

namespace HKPartsEcommerce.Application.Features.UrlRedirects;

/// <summary>
/// Turns an old (PHP-era) site path into its storefront URL, like PHP's catch-all slug route: active URL
/// redirects first (followed up to <see cref="MaxHops"/> times), then renamed site paths, then live CMS page,
/// enabled category, published product and enabled brand slugs. Null when nothing matches.
/// </summary>
public record ResolveStorefrontPathQuery(string Path) : IRequest<ResolvedPathDto?>;

public class ResolveStorefrontPathQueryHandler : IRequestHandler<ResolveStorefrontPathQuery, ResolvedPathDto?>
{
    private const int MaxHops = 5;

    // PHP paths that were renamed on this site (kept in step with LEGACY_PATHS in the storefront layout-api.js).
    private static readonly Dictionary<string, string> LegacyPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["shipping"] = "/shop/page/shipping-returns",
        ["privacy--terms"] = "/shop/page/privacy-policy",
        ["customer/dashboard"] = "/shop/account",
        ["customer/login"] = "/auth/login",
        ["cart"] = "/shop/cart",
        ["checkout"] = "/shop/checkout",
        ["media-center"] = "/shop/media-center",
        ["home-page/media-center"] = "/shop/media-center",
        ["home-page"] = "/",
        ["ffl-search"] = "/shop/ffl-search",
    };

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public ResolveStorefrontPathQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<ResolvedPathDto?> Handle(ResolveStorefrontPathQuery request, CancellationToken ct)
    {
        var path = UrlRedirectPaths.Normalize(request.Path);
        if (path.Length == 0) return new ResolvedPathDto { Url = "/", MatchedBy = "legacy" };

        int? status = null;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var hop = 0; hop < MaxHops && seen.Add(path); hop++)
        {
            var current = path;
            var redirect = await _db.UrlRedirects.AsNoTracking()
                .Where(r => r.IsActive && r.SourcePath == current)
                .Select(r => new { r.TargetUrl, r.StatusCode })
                .FirstOrDefaultAsync(ct);
            if (redirect is null) break;

            status ??= redirect.StatusCode is 302 ? 302 : 301;
            var target = redirect.TargetUrl.Trim();
            if (UrlRedirectPaths.IsAbsoluteHttp(target))
                return new ResolvedPathDto { Url = target, IsExternal = true, StatusCode = status.Value, MatchedBy = "redirect" };
            // A path already in storefront form needs no further lookup.
            if (target == "/" || target.StartsWith("/shop/", StringComparison.OrdinalIgnoreCase) || target.StartsWith("/auth/", StringComparison.OrdinalIgnoreCase))
                return new ResolvedPathDto { Url = target, StatusCode = status.Value, MatchedBy = "redirect" };

            path = UrlRedirectPaths.Normalize(target);
            if (path.Length == 0) return new ResolvedPathDto { Url = "/", StatusCode = status.Value, MatchedBy = "redirect" };
        }

        var match = await MatchAsync(path, ct);
        if (match is not null)
        {
            if (status is not null) match.MatchedBy = "redirect";
            match.StatusCode = status ?? 301;
            return match;
        }

        return null;
    }

    private async Task<ResolvedPathDto?> MatchAsync(string path, CancellationToken ct)
    {
        if (LegacyPaths.TryGetValue(path, out var legacy)) return new ResolvedPathDto { Url = legacy, MatchedBy = "legacy" };
        if (path.StartsWith("media/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("media-category/", StringComparison.OrdinalIgnoreCase))
            return new ResolvedPathDto { Url = "/shop/" + EscapePath(path), MatchedBy = "legacy" };

        var now = _clock.UtcNow;
        var page = await _db.CMSPages.AsNoTracking().Where(CmsPageRules.IsLive(now))
            .Where(p => p.Slug == path).Select(p => p.Slug).FirstOrDefaultAsync(ct);
        if (page is not null) return new ResolvedPathDto { Url = "/shop/page/" + Uri.EscapeDataString(page), MatchedBy = "page" };

        var category = await _db.Categories.AsNoTracking()
            .Where(c => c.IsEnabled && c.Slug == path).Select(c => c.Slug).FirstOrDefaultAsync(ct);
        if (category is not null) return new ResolvedPathDto { Url = "/shop/category/" + EscapePath(category), MatchedBy = "category" };

        var product = await _db.Products.AsNoTracking()
            .Where(p => p.IsPublished && p.Slug == path).Select(p => p.Slug).FirstOrDefaultAsync(ct);
        if (product is not null) return new ResolvedPathDto { Url = "/shop/product/" + EscapePath(product), MatchedBy = "product" };

        var brandId = await _db.Manufacturers.AsNoTracking()
            .Where(m => m.IsEnabled && m.Slug == path).Select(m => (Guid?)m.Id).FirstOrDefaultAsync(ct);
        if (brandId is not null) return new ResolvedPathDto { Url = "/shop/search?manufacturerId=" + brandId, MatchedBy = "brand" };

        return null;
    }

    // Slugs may span segments (hk-parts/mr556416): escape each segment, keep the slashes.
    private static string EscapePath(string path)
        => string.Join('/', path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
}
