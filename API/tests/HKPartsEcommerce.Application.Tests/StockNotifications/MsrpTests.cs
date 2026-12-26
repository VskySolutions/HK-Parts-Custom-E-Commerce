using System.Text;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Features.Products;
using HKPartsEcommerce.Application.Features.StorefrontCatalog;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.StockNotifications;

/// <summary>MSRP in the product CSV and on the compare page (PHP parity).</summary>
public class MsrpTests : GiftCertificateTestBase
{
    [Fact]
    public async Task Import_sets_clears_or_keeps_the_msrp_and_export_writes_it()
    {
        var tax = "Tax " + Guid.NewGuid().ToString("N");
        SeedTaxCategory(tax);
        var sku = "M" + Guid.NewGuid().ToString("N")[..12];

        async Task<ImportResultDto> Import(string header, string cells)
        {
            await using var db = NewContext();
            return await new ImportProductsCommandHandler(db).Handle(
                new ImportProductsCommand(Encoding.UTF8.GetBytes($"Name,Sku,ProductType,TaxCategory,Price{header}\nBarrel,{sku},Simple,{tax},90{cells}\n")), default);
        }
        async Task<decimal?> Msrp()
        {
            await using var db = NewContext();
            return (await db.Products.AsNoTracking().SingleAsync(p => p.Sku == sku)).Msrp;
        }

        Assert.True((await Import(",Msrp", ",120.50")).Success);
        Assert.Equal(120.50m, await Msrp());

        await using (var db = NewContext())
        {
            var csv = Encoding.UTF8.GetString((await new ExportProductsQueryHandler(db, new FakeCurrentUser(), new FixedClock(DateTime.UtcNow)).Handle(new ExportProductsQuery(), default)).Content);
            Assert.Contains("Price,Msrp,StockQuantity", csv);
            Assert.Contains($"{sku},Simple,90.00,120.50,", csv);
        }

        Assert.True((await Import("", "")).Success);
        Assert.Equal(120.50m, await Msrp());

        Assert.False((await Import(",Msrp", ",abc")).Success);
        Assert.False((await Import(",Msrp", ",-5")).Success);
        Assert.Equal(120.50m, await Msrp());

        Assert.True((await Import(",Msrp", ",")).Success);
        Assert.Null(await Msrp());
    }

    [Fact]
    public async Task Compare_returns_msrp_and_the_normal_price_of_a_sale_product()
    {
        var sale = SeedProduct(p => { p.IsPublished = true; p.Price = 100m; p.SalePrice = 80m; p.Msrp = 130m; });
        var plain = SeedProduct(p => { p.IsPublished = true; p.Price = 100m; });

        await using var db = NewContext();
        var result = await new CompareProductsQueryHandler(db, Groups(db)).Handle(new CompareProductsQuery(new List<Guid> { sale, plain }), default);

        Assert.Equal((80m, 100m, 100m, 130m), (result.Products[0].Price, result.Products[0].OldPrice, result.Products[0].ListPrice, result.Products[0].Msrp));
        Assert.Null(result.Products[1].OldPrice);
        Assert.Null(result.Products[1].Msrp);
    }
}
