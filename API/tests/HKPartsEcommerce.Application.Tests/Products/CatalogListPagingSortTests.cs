using HKPartsEcommerce.Application.Features.Categories;
using HKPartsEcommerce.Application.Features.Manufacturers;
using HKPartsEcommerce.Application.Features.PriceRules;
using HKPartsEcommerce.Application.Features.Products;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Products;

/// <summary>
/// Catalog admin grids page and sort server-side: walking every page for a sort column must return each row
/// exactly once, in the requested order, with the right total.
/// </summary>
public class CatalogListPagingSortTests : CatalogTestBase
{
    private static readonly string[] Names = { "Kilo", "Alpha", "Juliet", "Echo", "Bravo", "India", "Delta", "Lima", "Charlie", "Golf", "Hotel", "Foxtrot" };

    private async Task<List<string>> WalkAsync(Func<int, Task<(IEnumerable<string> Names, int Total)>> page, int pageSize, int expectedTotal)
    {
        var all = new List<string>();
        for (var p = 1; p <= (expectedTotal + pageSize - 1) / pageSize; p++)
        {
            var (names, total) = await page(p);
            Assert.Equal(expectedTotal, total);
            all.AddRange(names);
        }
        return all;
    }

    [Theory]
    [InlineData("name", false)]
    [InlineData("name", true)]
    [InlineData("price", false)]
    [InlineData("price", true)]
    public async Task Products_page_and_sort(string sortBy, bool descending)
    {
        var taxId = SeedTaxCategory();
        for (var i = 0; i < Names.Length; i++)
        {
            var n = Names[i];
            SeedProduct(p => { p.Name = n; p.Sku = "SKU-" + n; p.Price = Array.IndexOf(Names, n) * 3 % 11 + 1; }, taxId);
        }

        var all = await WalkAsync(async p =>
        {
            var r = await new ListProductsQueryHandler(NewContext()).Handle(new ListProductsQuery(Page: p, PageSize: 5, SortBy: sortBy, SortDescending: descending), CancellationToken.None);
            Assert.True(r.Items.Count <= 5);
            return (r.Items.Select(x => x.Name + "|" + x.Price), r.TotalCount);
        }, 5, Names.Length);

        Assert.Equal(Names.Length, all.Distinct().Count());
        var keys = all.Select(x => x.Split('|')).ToList();
        if (sortBy == "name")
        {
            var expected = descending ? Names.OrderByDescending(x => x) : Names.OrderBy(x => x);
            Assert.Equal(expected, keys.Select(k => k[0]));
        }
        else
        {
            var prices = keys.Select(k => decimal.Parse(k[1])).ToList();
            Assert.Equal(descending ? prices.OrderByDescending(x => x) : prices.OrderBy(x => x), prices);
        }
    }

    [Fact]
    public async Task Products_all_rows_option_returns_everything()
    {
        var taxId = SeedTaxCategory();
        foreach (var n in Names) SeedProduct(p => p.Name = n, taxId);

        var r = await new ListProductsQueryHandler(NewContext()).Handle(new ListProductsQuery(Page: 1, PageSize: 0, SortBy: "name"), CancellationToken.None);

        Assert.Equal(Names.Length, r.Items.Count);
        Assert.Equal(Names.OrderBy(x => x), r.Items.Select(x => x.Name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Categories_page_and_sort_by_name(bool descending)
    {
        await using (var db = NewContext())
        {
            foreach (var n in Names) db.Categories.Add(new Category { Name = n });
            await db.SaveChangesAsync();
        }

        var all = await WalkAsync(async p =>
        {
            var r = await new ListCategoriesQueryHandler(NewContext()).Handle(new ListCategoriesQuery(p, 5, null, "name", descending), CancellationToken.None);
            return (r.Items.Select(x => x.Name), r.TotalCount);
        }, 5, Names.Length);

        Assert.Equal(descending ? Names.OrderByDescending(x => x) : Names.OrderBy(x => x), all);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Manufacturers_page_and_sort_by_name(bool descending)
    {
        foreach (var n in Names) SeedManufacturer(n);

        var all = await WalkAsync(async p =>
        {
            var r = await new ListManufacturersQueryHandler(NewContext()).Handle(new ListManufacturersQuery(p, 5, null, "name", descending), CancellationToken.None);
            return (r.Items.Select(x => x.Name), r.TotalCount);
        }, 5, Names.Length);

        Assert.Equal(descending ? Names.OrderByDescending(x => x) : Names.OrderBy(x => x), all);
    }

    [Fact]
    public async Task Products_sort_by_inventory_type_column()
    {
        var taxId = SeedTaxCategory();
        SeedProduct(p => { p.Name = "Grouped one"; p.ProductType = ProductType.Grouped; }, taxId);
        SeedProduct(p => { p.Name = "Simple one"; p.ProductType = ProductType.Simple; }, taxId);

        var asc = await new ListProductsQueryHandler(NewContext()).Handle(new ListProductsQuery(SortBy: "type"), CancellationToken.None);
        var desc = await new ListProductsQueryHandler(NewContext()).Handle(new ListProductsQuery(SortBy: "type", SortDescending: true), CancellationToken.None);

        Assert.Equal(asc.Items.Select(i => i.Name).Reverse(), desc.Items.Select(i => i.Name));
        Assert.Equal(asc.Items.OrderBy(i => i.ProductType).Select(i => i.Name), asc.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task Price_rules_all_rows_option_returns_everything()
    {
        await using (var db = NewContext())
        {
            foreach (var n in Names) db.PriceRules.Add(new PriceRule { Name = n, DiscountAmount = 5 });
            await db.SaveChangesAsync();
        }

        var r = await new ListPriceRulesHandler(NewContext(), new FixedClock(DateTime.UtcNow)).Handle(new ListPriceRulesQuery(Page: 1, PageSize: 0, Sort: "name", Dir: "desc"), CancellationToken.None);

        Assert.Equal(Names.Length, r.TotalCount);
        Assert.Equal(Names.OrderByDescending(x => x), r.Items.Select(i => i.Name));
    }
}
