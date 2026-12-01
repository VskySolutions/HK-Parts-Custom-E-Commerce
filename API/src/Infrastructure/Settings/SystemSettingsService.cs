using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Settings;

/// <summary>
/// Loads every system setting once into memory (keyed by scope), like the PHP cache tag
/// <c>system_{store}</c>. The cache lives 12 hours or until a save flushes it.
/// </summary>
public class SystemSettingsService : ISystemSettingsService
{
    private const string CacheKey = "system-settings:all";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(12);

    private readonly IApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public SystemSettingsService(IApplicationDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<string?> GetAsync(string code, Guid? storeId = null, CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(storeId, cancellationToken);
        return all.TryGetValue(code, out var value) ? value : null;
    }

    public async Task<IReadOnlyDictionary<string, string?>> GetAllAsync(Guid? storeId = null, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadAsync(cancellationToken);
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (snapshot.TryGetValue(Guid.Empty, out var defaults))
            foreach (var (k, v) in defaults) result[k] = v;
        if (storeId is { } id && id != Guid.Empty && snapshot.TryGetValue(id, out var store))
            foreach (var (k, v) in store) result[k] = v;
        return result;
    }

    public void FlushCache() => _cache.Remove(CacheKey);

    // Guid.Empty stands for the "all stores" scope.
    private async Task<Dictionary<Guid, Dictionary<string, string?>>> LoadAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out Dictionary<Guid, Dictionary<string, string?>>? cached) && cached is not null)
            return cached;

        var rows = await _db.SystemSettings
            .AsNoTracking()
            .Select(s => new { s.StoreId, s.Code, s.Value })
            .ToListAsync(ct);

        var snapshot = rows
            .GroupBy(r => r.StoreId ?? Guid.Empty)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(r => r.Code, StringComparer.OrdinalIgnoreCase)
                      .ToDictionary(x => x.Key, x => x.First().Value, StringComparer.OrdinalIgnoreCase));

        _cache.Set(CacheKey, snapshot, CacheTtl);
        return snapshot;
    }
}
