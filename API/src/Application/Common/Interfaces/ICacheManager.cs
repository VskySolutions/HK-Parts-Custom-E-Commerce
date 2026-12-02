namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>One clearable group of the application's in-memory cache (Tools → Manage Cache).</summary>
public sealed record CacheGroupInfo(string Key, string Name, string Description, int Entries);

/// <summary>
/// Lists and clears the in-memory cache by group (PHP Manage Cache: settings, layout, images, product
/// collections). Security state (rate limiters, OAuth nonces, uploads in progress) is never touched.
/// The cache is per server process: on a multi-server deployment each server clears only its own copy.
/// </summary>
public interface ICacheManager
{
    IReadOnlyList<CacheGroupInfo> List();

    /// <summary>Clears one group; returns how many entries were removed. Unknown key → 0.</summary>
    int Clear(string groupKey);

    /// <summary>Clears every group; returns how many entries were removed.</summary>
    int ClearAll();
}
