using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Infrastructure.Customers;
using HKPartsEcommerce.Infrastructure.Pricing;
using HKPartsEcommerce.Application.Features.ProductSearch;
using HKPartsEcommerce.Application.Features.StorefrontCatalog;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.StockNotifications;

/// <summary>Listings carry the real stock, because the storefront hides the buy buttons of out-of-stock cards.</summary>
public class ListingStockTests : GiftCertificateTestBase
{
    [Fact]
    public async Task Brand_related_and_search_listings_report_stock()
    {
        var brand = SeedManufacturer("HK " + Guid.NewGuid().ToString("N"));
        var name = "Z" + Guid.NewGuid().ToString("N");
        var inStock = InStock(SeedProduct(p => { p.Name = name + " a"; p.IsPublished = true; p.ManufacturerId = brand; }), 7);
        var marked = InStock(SeedProduct(p => { p.Name = name + " b"; p.IsPublished = true; p.ManufacturerId = brand; p.StockStatusOverride = StockStatus.OutOfStock; }), 4);
        await using (var seed = NewContext())
        {
            seed.ProductRelationships.Add(new ProductRelationship { ProductId = marked, RelatedProductId = inStock, RelationshipType = ProductRelationshipType.Related });
            await seed.SaveChangesAsync();
        }

        await using var db = NewContext();
        var brandPage = await new BrowseByManufacturerQueryHandler(db, Groups(db)).Handle(new BrowseByManufacturerQuery(brand.ToString()), default);
        Assert.Equal(7, brandPage.Items.Single(i => i.Id == inStock).StockQuantity);
        Assert.True(brandPage.Items.Single(i => i.Id == marked).MarkedOutOfStock);

        var detail = await new GetProductDetailQueryHandler(db, Groups(db)).Handle(new GetProductDetailQuery(marked.ToString()), default);
        Assert.True(detail.MarkedOutOfStock);
        Assert.Equal(7, Assert.Single(detail.RelatedProducts).StockQuantity);

        var found = await new SearchProductsQueryHandler(db, Groups(db), Settings(db)).Handle(new SearchProductsQuery(name, null, null, null, null, null, null), default);
        Assert.Equal(7, found.Items.Single(i => i.Id == inStock).StockQuantity);
        Assert.True(found.Items.Single(i => i.Id == marked).MarkedOutOfStock);
    }

    [Fact]
    public async Task Sale_and_condition_badges_reach_listings_and_detail()
    {
        var brand = SeedManufacturer("HK " + Guid.NewGuid().ToString("N"));
        var name = "Z" + Guid.NewGuid().ToString("N");
        var isNew = SeedSpecificationOption("Condition", "New");
        var other = SeedSpecificationOption("Size", "Large");
        Guid Item(string suffix, decimal? sale, DateTime? from = null, DateTime? to = null)
        {
            var id = SeedProduct(p =>
            {
                p.Name = name + suffix; p.IsPublished = true; p.ManufacturerId = brand; p.Price = 100m;
                p.SalePrice = sale; p.SaleStartDateUtc = from; p.SaleEndDateUtc = to;
            });
            using var db = NewContext();
            foreach (var option in new[] { isNew, other })
                db.ProductSpecificationValues.Add(new ProductSpecificationValue { ProductId = id, SpecificationAttributeOptionId = option });
            db.SaveChanges();
            return id;
        }
        var now = DateTime.UtcNow;
        var sale = Item(" sale", 80m);
        var ended = Item(" ended", 80m, to: now.AddDays(-2));
        var upcoming = Item(" upcoming", 80m, from: now.AddDays(2));
        var notLower = Item(" notlower", 100m);

        await using var ctx = NewContext();
        // The badge uses the real time, so prices must too (the base class clock is a fixed date).
        var groups = new CustomerGroupService(ctx, new FakeCurrentUser(), new PriceResolver(ctx, new FixedClock(now)));
        var brandPage = await new BrowseByManufacturerQueryHandler(ctx, groups).Handle(new BrowseByManufacturerQuery(brand.ToString()), default);
        var found = await new SearchProductsQueryHandler(ctx, groups, Settings(ctx)).Handle(new SearchProductsQuery(name, null, null, null, null, null, null), default);
        var detail = await new GetProductDetailQueryHandler(ctx, groups).Handle(new GetProductDetailQuery(sale.ToString()), default);

        Assert.All(brandPage.Items, i => Assert.Equal("New", i.Condition));
        Assert.All(found.Items, i => Assert.Equal("New", i.Condition));
        Assert.Equal(sale, Assert.Single(brandPage.Items, i => i.OnSale).Id);
        Assert.Equal(sale, Assert.Single(found.Items, i => i.OnSale).Id);
        Assert.Equal((80m, 100m), (brandPage.Items.Single(i => i.Id == sale).Price, brandPage.Items.Single(i => i.Id == sale).OldPrice));
        Assert.All(brandPage.Items.Where(i => i.Id != sale), i => Assert.Null(i.OldPrice));
        Assert.Equal(("New", true, 80m, 100m), (detail.Condition, detail.OnSale, detail.Price, detail.OldPrice));
        Assert.Equal(4, new[] { sale, ended, upcoming, notLower }.Intersect(found.Items.Select(i => i.Id)).Count());
    }

    [Fact]
    public async Task Detail_lists_filled_in_attributes_without_the_video_embed()
    {
        var option = SeedSpecificationOption("Condition", "New");
        var product = SeedProduct(p => p.IsPublished = true);
        await using (var seed = NewContext())
        {
            void Field(string name, string code, string? value, bool active = true) => seed.ProductCustomFieldValues.Add(new ProductCustomFieldValue
            {
                ProductId = product, Value = value,
                ProductCustomField = new ProductCustomField { Name = name, Code = code, IsActive = active },
            });
            Field("Caliber", "caliber", "9mm");
            Field("Color", "color", "");
            Field("Old", "old", "x", active: false);
            Field("Product Video", "product_video", "<iframe></iframe>");
            seed.ProductSpecificationValues.Add(new ProductSpecificationValue { ProductId = product, SpecificationAttributeOptionId = option });
            await seed.SaveChangesAsync();
        }

        await using var db = NewContext();
        var detail = await new GetProductDetailQueryHandler(db, Groups(db)).Handle(new GetProductDetailQuery(product.ToString()), default);
        Assert.Equal(new[] { "Caliber=9mm", "Condition=New" }, detail.Specifications.Select(s => s.Name + "=" + s.Value));
    }
}
