using System.Net;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.StockNotifications;

/// <summary>A product, or one variant of it.</summary>
public readonly record struct StockItemKey(Guid ProductId, Guid? VariantId);

public static class StockItems
{
    /// <summary>
    /// Whether each item is really in stock: total over all stores less reserved is above 0 and it is not marked
    /// out of stock. Backorders do not count. Items that are not on sale at all (deleted, unpublished, or a
    /// disabled variant) are left out of the result.
    /// </summary>
    public static async Task<Dictionary<StockItemKey, bool>> InStockAsync(
        IApplicationDbContext db, IReadOnlyCollection<StockItemKey> items, CancellationToken ct)
    {
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.IsPublished)
            .Select(p => new { p.Id, p.StockStatusOverride })
            .ToDictionaryAsync(p => p.Id, p => p.StockStatusOverride, ct);

        var variantIds = items.Where(i => i.VariantId != null).Select(i => i.VariantId!.Value).Distinct().ToList();
        var variants = variantIds.Count == 0
            ? new HashSet<Guid>()
            : (await db.ProductVariants.AsNoTracking()
                .Where(v => variantIds.Contains(v.Id) && v.IsEnabled).Select(v => v.Id).ToListAsync(ct)).ToHashSet();

        var totals = (await db.InventoryLevels.AsNoTracking()
                .Where(l => productIds.Contains(l.ProductId) && l.Store != null)
                .GroupBy(l => new { l.ProductId, l.ProductVariantId })
                .Select(g => new { g.Key.ProductId, g.Key.ProductVariantId, Available = g.Sum(l => l.StockQuantity - l.ReservedQuantity) })
                .ToListAsync(ct))
            .ToDictionary(x => new StockItemKey(x.ProductId, x.ProductVariantId), x => x.Available);

        var result = new Dictionary<StockItemKey, bool>();
        foreach (var item in items)
        {
            if (!products.TryGetValue(item.ProductId, out var status) || (item.VariantId is Guid v && !variants.Contains(v)))
                continue;
            result[item] = status != StockStatus.OutOfStock && totals.GetValueOrDefault(item) > 0;
        }
        return result;
    }
}

/// <summary>
/// Sends the "back in stock" emails (PHP <c>edreamz:BackInStock</c>). Looks at the stock itself rather than at who
/// changed it, so every way of restocking counts: product screen, scanner, Data Pump, returns, direct SQL.
/// As on the PHP site the switch is the email template's Enabled flag; while it is off, requests keep waiting.
/// </summary>
public static class BackInStockEmails
{
    public const string TemplateKey = "back-in-stock";
    private const int BatchSize = 200;

    /// <param name="linksArePublic">False when product links would point at localhost: nothing is sent.</param>
    /// <returns>Emails queued, and whether any were held back because the links are not public.</returns>
    public static async Task<(int Sent, bool HeldBack)> RunAsync(
        IApplicationDbContext db, IEmailTemplateSender templates, IStorefrontUrlBuilder urls, DateTime nowUtc,
        bool linksArePublic, CancellationToken ct)
    {
        var items = (await db.StockNotifications.AsNoTracking()
                .Where(n => n.Status == StockNotificationStatus.Pending)
                .Select(n => new { n.ProductId, n.ProductVariantId }).Distinct().ToListAsync(ct))
            .Select(x => new StockItemKey(x.ProductId, x.ProductVariantId)).ToList();
        if (items.Count == 0)
            return (0, false);

        var inStock = await StockItems.InStockAsync(db, items, ct);

        // Out of stock now: the next time the item is in stock is a real return.
        var outProducts = inStock.Where(x => !x.Value && x.Key.VariantId == null).Select(x => x.Key.ProductId).ToList();
        var outVariants = inStock.Where(x => !x.Value && x.Key.VariantId != null).Select(x => x.Key.VariantId!.Value).ToList();
        await db.StockNotifications
            .Where(n => n.Status == StockNotificationStatus.Pending && !n.SeenOutOfStock
                        && ((n.ProductVariantId == null && outProducts.Contains(n.ProductId))
                            || (n.ProductVariantId != null && outVariants.Contains(n.ProductVariantId.Value))))
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.SeenOutOfStock, true), ct);

        if (!await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.TemplateKey == TemplateKey && t.Enabled, ct))
            return (0, false);

        var backProducts = inStock.Where(x => x.Value && x.Key.VariantId == null).Select(x => x.Key.ProductId).ToList();
        var backVariants = inStock.Where(x => x.Value && x.Key.VariantId != null).Select(x => x.Key.VariantId!.Value).ToList();
        var ready = await db.StockNotifications.AsNoTracking()
            .Where(n => n.Status == StockNotificationStatus.Pending && n.SeenOutOfStock
                        && ((n.ProductVariantId == null && backProducts.Contains(n.ProductId))
                            || (n.ProductVariantId != null && backVariants.Contains(n.ProductVariantId.Value)))
                        && n.Customer != null && n.Customer.User != null && n.Customer.User.IsActive && n.Customer.User.Email != "")
            .OrderBy(n => n.SignedUpOnUtc)
            .Take(BatchSize)
            .Select(n => new
            {
                n.ProductId,
                n.ProductVariantId,
                CustomerId = n.CustomerId!.Value,
                n.Customer!.User!.Email,
                n.Customer.FirstName,
                n.Customer.LastName,
                ProductName = n.Product!.Name,
                n.Product.Slug,
                n.Product.Sku,
            })
            .ToListAsync(ct);
        if (ready.Count == 0)
            return (0, false);
        if (!linksArePublic)
            return (0, true);

        var sent = 0;
        // The PHP site let a customer sign up for the same item several times: they still get one email.
        foreach (var group in ready.GroupBy(r => new { r.CustomerId, r.ProductId, r.ProductVariantId }))
        {
            var r = group.First();

            // Claim and queue together. Another API instance on the same database waits on the row lock and then
            // finds nothing left to claim, so nobody is emailed twice; a failure puts the request back.
            await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
            var claimed = await db.StockNotifications
                .Where(n => n.CustomerId == r.CustomerId && n.ProductId == r.ProductId
                            && n.ProductVariantId == r.ProductVariantId
                            && n.Status == StockNotificationStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.Status, StockNotificationStatus.Sent)
                    .SetProperty(n => n.SentOnUtc, nowUtc)
                    .SetProperty(n => n.UpdatedOnUtc, nowUtc), ct);
            if (claimed == 0)
                continue;

            var name = $"{r.FirstName} {r.LastName}".Trim();
            await templates.SendAsync(TemplateKey, r.Email, name.Length == 0 ? null : name, new Dictionary<string, string>
            {
                ["customerName"] = name.Length == 0 ? "there" : WebUtility.HtmlEncode(name),
                ["productName"] = r.ProductName,
                ["productSku"] = r.Sku ?? string.Empty,
                ["productUrl"] = urls.ProductUrl(string.IsNullOrWhiteSpace(r.Slug) ? r.ProductId.ToString() : r.Slug),
            }, ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
            sent++;
        }
        return (sent, false);
    }
}
