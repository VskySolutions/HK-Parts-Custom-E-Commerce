using Microsoft.Extensions.Caching.Memory;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Caching;

/// <summary>
/// Manage Cache over the shared <see cref="IMemoryCache"/>: each group is a set of key prefixes used by the
/// services that cache (settings, SEO sitemap, tax quotes, carrier rates, eBay metadata, email-domain MX
/// lookups). Keys outside these groups — rate limiters, eBay OAuth nonces, media uploads in progress — are
/// deliberately not clearable here.
/// </summary>
public class CacheManager : ICacheManager
{
    private sealed record Group(string Key, string Name, string Description, string[] Prefixes);

    private static readonly Group[] Groups =
    {
        new("settings", "Settings", "Platform, checkout, catalog and system settings read from the database.", new[] { "setting:", "system-settings:" }),
        new("seo", "SEO & sitemap", "The generated sitemap.xml.", new[] { "seo:" }),
        new("tax", "Tax quotes", "Tax amounts returned by the tax provider for recent carts.", new[] { "tax:" }),
        new("shipping", "Shipping rates", "Live carrier rate quotes (UPS, FedEx, USPS).", new[] { "carrier-rates:", "fedex-rate:", "ups-rate:", "usps-rate:" }),
        new("ebay", "eBay metadata", "eBay business policies, item aspects, conditions and compatibility lists.", new[] { "ebay:policies:", "ebay:aspects:", "ebay:conditions:", "ebay:compat:" }),
        new("feeds", "Google Shopping feed", "The generated Google Shopping XML (rebuilt on the next request).", new[] { "feeds:" }),
        new("email-domains", "Email domain checks", "Cached mail-server (MX) lookups used to validate shopper email addresses.", new[] { "mx:" }),
    };

    private readonly IMemoryCache _cache;

    public CacheManager(IMemoryCache cache) => _cache = cache;

    public IReadOnlyList<CacheGroupInfo> List()
    {
        var keys = Keys();
        return Groups.Select(g => new CacheGroupInfo(g.Key, g.Name, g.Description, keys.Count(k => Matches(g, k)))).ToList();
    }

    public int Clear(string groupKey)
    {
        var group = Groups.FirstOrDefault(g => string.Equals(g.Key, groupKey, StringComparison.OrdinalIgnoreCase));
        return group is null ? 0 : Remove(k => Matches(group, k));
    }

    public int ClearAll() => Remove(k => Groups.Any(g => Matches(g, k)));

    private int Remove(Func<string, bool> predicate)
    {
        var removed = 0;
        foreach (var key in Keys().Where(predicate))
        {
            _cache.Remove(key);
            removed++;
        }
        return removed;
    }

    private static bool Matches(Group g, string key) => g.Prefixes.Any(p => key.StartsWith(p, StringComparison.Ordinal));

    private List<string> Keys() =>
        _cache is MemoryCache mc ? mc.Keys.OfType<string>().ToList() : new List<string>();
}
