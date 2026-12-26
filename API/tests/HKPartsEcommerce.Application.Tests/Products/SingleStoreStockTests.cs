using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Features.Inventory;
using HKPartsEcommerce.Application.Features.InventoryScanner;
using HKPartsEcommerce.Application.Features.Products;
using HKPartsEcommerce.Application.Features.Stores;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Infrastructure.Inventory;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Products;

/// <summary>Single-store mode: the product list, Inventory page, product page and scanner show one quantity.</summary>
public class SingleStoreStockTests : CatalogTestBase
{
    /// <summary>47 units at a switched-off store, -2 at the enabled (primary) one: 45 in total.</summary>
    private async Task<(Guid Product, Guid Primary, Guid Other)> SeedAsync(bool multiStore = false)
    {
        var productId = SeedProduct(p => { p.Sku = "SPLIT-1"; p.Price = 5m; });
        await using var db = NewContext();
        var other = new Store { Name = "A switched off", IsEnabled = false };
        var primary = new Store { Name = "B primary", IsEnabled = true };
        db.Stores.AddRange(other, primary);
        db.InventoryLevels.AddRange(
            new InventoryLevel { ProductId = productId, StoreId = other.Id, StockQuantity = 47, LowStockThreshold = 5 },
            new InventoryLevel { ProductId = productId, StoreId = primary.Id, StockQuantity = -2 });
        if (multiStore)
            db.PlatformSettings.Add(new PlatformSetting { Key = StoreMode.MultiStoreEnabledKey, Value = "true" });
        await db.SaveChangesAsync();
        return (productId, primary.Id, other.Id);
    }

    private async Task<(int ProductList, int Inventory, int ProductPage, int Scanner)> ReadAsync(Guid productId, Guid storeId)
    {
        await using var db = NewContext();
        var list = await new ListProductsQueryHandler(db).Handle(new ListProductsQuery(Search: "SPLIT-1"), default);
        var inventory = await new ListInventoryQueryHandler(db).Handle(new ListInventoryQuery(StoreId: storeId, PageSize: 0), default);
        var levels = await new GetProductInventoryQueryHandler(db).Handle(new GetProductInventoryQuery(productId), default);
        var scan = await new LookupScannedProductQueryHandler(db).Handle(new LookupScannedProductQuery("SPLIT-1"), default);
        return (Assert.Single(list.Items).StockQuantity,
            Assert.Single(inventory.Items, l => l.ProductId == productId).StockQuantity,
            levels.Where(l => l.StoreId == storeId).Sum(l => l.StockQuantity),
            scan.Product!.QtyInStock);
    }

    private async Task SetAsync(Guid productId, Guid storeId, int qty, int? threshold = null)
    {
        await using var db = NewContext();
        var service = new InventoryService(db, new FakeAdminAlertService(), new FakeNoopPublisher());
        await new UpsertInventoryLevelCommandHandler(db, service)
            .Handle(new UpsertInventoryLevelCommand(productId, null, storeId, qty, threshold), default);
    }

    [Fact]
    public async Task Every_screen_shows_the_same_total()
    {
        var (product, primary, _) = await SeedAsync();
        Assert.Equal((45, 45, 45, 45), await ReadAsync(product, primary));
    }

    [Fact]
    public async Task Saving_a_quantity_makes_it_the_total_everywhere()
    {
        var (product, primary, other) = await SeedAsync();

        await SetAsync(product, primary, 30);

        Assert.Equal((30, 30, 30, 30), await ReadAsync(product, primary));
        await using var db = NewContext();
        var rows = await db.InventoryLevels.Where(l => l.ProductId == product).ToDictionaryAsync(l => l.StoreId);
        Assert.Equal((30, 5), (rows[primary].StockQuantity, rows[primary].LowStockThreshold));
        Assert.Equal((0, 0), (rows[other].StockQuantity, rows[other].LowStockThreshold));
    }

    [Fact]
    public async Task Saving_against_another_store_still_sets_the_total()
    {
        // Reported case: the page sent the switched-off store, so 50 was saved there and the product showed 50 - 11.
        var (product, primary, other) = await SeedAsync();

        await SetAsync(product, other, 60);

        Assert.Equal((60, 60, 60, 60), await ReadAsync(product, primary));
        await using var db = NewContext();
        var page = await new ListInventoryQueryHandler(db).Handle(new ListInventoryQuery(StoreId: other), default);
        Assert.Equal(60, Assert.Single(page.Items, l => l.ProductId == product).StockQuantity);
    }

    [Fact]
    public async Task Multi_store_mode_keeps_stock_per_store()
    {
        var (product, primary, other) = await SeedAsync(multiStore: true);

        await SetAsync(product, primary, 10);

        await using var db = NewContext();
        var rows = await db.InventoryLevels.Where(l => l.ProductId == product).ToDictionaryAsync(l => l.StoreId, l => l.StockQuantity);
        Assert.Equal((10, 47), (rows[primary], rows[other]));
        var page = await new ListInventoryQueryHandler(db).Handle(new ListInventoryQuery(StoreId: primary), default);
        Assert.Equal(10, Assert.Single(page.Items, l => l.ProductId == product).StockQuantity);
    }
}
