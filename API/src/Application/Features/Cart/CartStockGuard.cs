using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Features.Inventory;
using HKPartsEcommerce.Application.Features.Settings;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Cart;

/// <summary>
/// Refuses to put more of an item in the cart than is in stock, with a message the storefront shows. Uses the same
/// rule as checkout (<see cref="TotalStockCheck"/>: total over all stores less reserved, out-of-stock override,
/// backorders allowed by the item or by Catalog Config, and Settings → Checkout "Use inventory" switched off = no
/// check), so an item the cart accepts is never refused at checkout for stock, and vice versa.
/// Gift certificates and quote-only (inquiry) items are not stock-checked, as at checkout.
/// 409 with code OUT_OF_STOCK.
/// </summary>
public static class CartStockGuard
{
    public static async Task EnsureAsync(
        IApplicationDbContext db, ISettingsService? settings, Product product, Guid? variantId, int totalQuantity,
        CancellationToken ct)
    {
        if (product.ProductType == ProductType.GiftCard || product.IsInquiryOnly || totalQuantity <= 0)
            return;

        var checkoutSettings = await CheckoutSettingsStore.LoadAsync(settings, ct);
        if (!checkoutSettings.UseInventory)
            return;

        var allowBackorders = await CatalogSettingsReader.GetBoolAsync(settings, CatalogSettingKeys.AllowBackorders, false, ct);
        var shortItem = await TotalStockCheck.FirstShortItemAsync(db,
            new[] { new StockCheckLine(product.Id, variantId, totalQuantity, product.Name) }, ct, allowBackorders);
        if (shortItem is null)
            return;

        var available = product.StockStatusOverride == StockStatus.OutOfStock
            ? 0
            : await db.InventoryLevels.AsNoTracking()
                .Where(l => l.ProductId == product.Id && l.ProductVariantId == variantId && l.Store != null)
                .SumAsync(l => (int?)(l.StockQuantity - l.ReservedQuantity), ct) ?? 0;

        var message = available <= 0
            ? $"Sorry, {product.Name} is out of stock."
            : $"Sorry, only {available} of {product.Name} {(available == 1 ? "is" : "are")} in stock.";
        throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.OutOfStock, message,
            new Dictionary<string, object?> { ["item"] = product.Name, ["available"] = Math.Max(0, available) });
    }
}
