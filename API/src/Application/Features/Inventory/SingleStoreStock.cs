using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Stores;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Inventory;

/// <summary>
/// Single-store mode has one stock number per product/variant, but the database can still hold rows for other
/// stores (e.g. a store that was switched off). The product list, cart and checkout count every row, so the
/// inventory screens must too: reads show the total as the primary store's stock, and setting the primary
/// store's quantity makes it the total by emptying the other rows. Multi-store mode is untouched.
/// </summary>
public static class SingleStoreStock
{
    /// <summary>The primary store's id in single-store mode; null in multi-store mode or when no store exists.</summary>
    public static async Task<Guid?> StoreIdAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var value = await db.PlatformSettings.AsNoTracking()
            .Where(s => s.Key == StoreMode.MultiStoreEnabledKey)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return StoreMode.IsOn(value) ? null : await StoreMode.PrimaryStoreIdAsync(db, ct);
    }

    /// <summary>One level per product/variant, held at <paramref name="storeId"/>, adding up every store's row.</summary>
    public static List<InventoryLevel> Merge(IEnumerable<InventoryLevel> levels, Guid storeId)
        => levels.GroupBy(l => (l.ProductId, l.ProductVariantId)).Select(g =>
        {
            var own = g.FirstOrDefault(l => l.StoreId == storeId);
            return new InventoryLevel
            {
                Id = (own ?? g.First()).Id,
                ProductId = g.Key.ProductId,
                ProductVariantId = g.Key.ProductVariantId,
                StoreId = storeId,
                StockQuantity = g.Sum(l => l.StockQuantity),
                ReservedQuantity = g.Sum(l => l.ReservedQuantity),
                LowStockThreshold = own is { LowStockThreshold: > 0 } ? own.LowStockThreshold : g.Max(l => l.LowStockThreshold),
                LowStockAlerted = g.Any(l => l.LowStockAlerted),
            };
        }).ToList();

    /// <summary>
    /// In single-store mode, when <paramref name="level"/> is the primary store's row: empties the item's rows at
    /// other stores (keeping their low-stock threshold if the primary has none) so its quantity is the total.
    /// Changes are tracked, not saved.
    /// </summary>
    public static async Task AbsorbOtherStoresAsync(IApplicationDbContext db, InventoryLevel level, bool keepThreshold, CancellationToken ct)
    {
        if (await StoreIdAsync(db, ct) != level.StoreId)
            return;

        var others = await db.InventoryLevels
            .Where(l => l.ProductId == level.ProductId && l.ProductVariantId == level.ProductVariantId && l.StoreId != level.StoreId)
            .ToListAsync(ct);
        if (keepThreshold && level.LowStockThreshold == 0 && others.Count > 0)
            level.LowStockThreshold = others.Max(l => l.LowStockThreshold);
        foreach (var other in others)
        {
            other.StockQuantity = 0;
            other.LowStockThreshold = 0; // an emptied row must not show up as low stock
            other.LowStockAlerted = false;
        }
    }
}
