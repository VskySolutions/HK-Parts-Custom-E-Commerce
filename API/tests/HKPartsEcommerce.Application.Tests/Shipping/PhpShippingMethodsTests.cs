using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Features.ShippingMethods;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Shipping;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Shipping;

/// <summary>PHP Table Rate, the free-shipping coupon and the Pickup method settings.</summary>
public class PhpShippingMethodsTests : CatalogTestBase
{
    private const string Table = "[{\"min\":0,\"max\":5,\"rate\":8},{\"min\":5.01,\"max\":20,\"rate\":15}]";

    private static ShippingRateLine Line(int qty, decimal? weightLb, decimal total) =>
        new(Guid.NewGuid(), qty, total, false, false, null, weightLb, null, null, null, null, null, 1, false);

    private async Task<IReadOnlyList<ShippingRateOption>> RateAsync(CarrierRateRequest request, params ShippingMethod[] methods)
    {
        await using var db = NewContext();
        var config = new ShippingProviderConfiguration { IsEnabled = true };
        config.Carriers.Add(new ShippingCarrierSetting { Carrier = ShippingCarrierType.Manual, IsEnabled = true });
        db.ShippingProviderConfigurations.Add(config);
        db.ShippingMethods.AddRange(methods);
        await db.SaveChangesAsync();
        using var provider = new ServiceCollection().BuildServiceProvider();
        return await new ShippingRateService(db, Array.Empty<ICarrierClient>(), provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ShippingRateService>.Instance).GetRatesAsync(request, default);
    }

    private static CarrierRateRequest Req(bool couponFree = false, params ShippingRateLine[] lines) =>
        new(new CarrierAddress("US", "FL", "33101", null, null), new CarrierAddress("US", "FL", "33139", null, null),
            1m, null, null, null, lines.Sum(l => l.LineTotal), lines, couponFree);

    private static ShippingMethod TableRate(string by) => new()
    { Name = "Table", MethodType = ShippingMethodType.TableRate, TableRateBy = by, TiersJson = Table, HandlingFee = 1m };

    [Theory]
    [InlineData(2, 2, 9)]     // 4 lb
    [InlineData(3, 4, 16)]    // 12 lb
    public async Task Table_rate_by_weight_uses_pounds_and_adds_handling(int qty, int lb, int expected)
        => Assert.Equal(expected, Assert.Single(await RateAsync(Req(false, Line(qty, lb, 100m)), TableRate("Weight"))).Rate);

    [Fact]
    public async Task Table_rate_outside_every_range_is_not_offered()
        => Assert.Empty(await RateAsync(Req(false, Line(10, 10m, 100m)), TableRate("Weight")));

    [Fact]
    public async Task Table_rate_by_price_uses_the_subtotal()
        => Assert.Equal(16m, Assert.Single(await RateAsync(Req(false, Line(1, 50m, 12m)), TableRate("Price"))).Rate);

    [Theory]
    [InlineData("[{\"min\":0,\"max\":5,\"rate\":8},{\"min\":4,\"max\":9,\"rate\":8}]", false)]
    [InlineData("[{\"min\":5,\"max\":1,\"rate\":8}]", false)]
    [InlineData("[{\"min\":0,\"max\":5}]", false)]
    [InlineData("[{\"min\":0,\"max\":5,\"rate\":8},{\"min\":5,\"max\":9,\"rate\":9}]", true)]
    public void Table_rows_are_validated(string json, bool valid)
        => Assert.Equal(valid, new CreateShippingMethodCommandValidator().Validate(
            new CreateShippingMethodCommand("T", ShippingMethodType.TableRate, TiersJson: json, TableRateBy: "Weight")).IsValid);

    [Fact]
    public async Task Coupon_offers_the_free_method_even_when_it_is_off_or_below_its_minimum_and_never_twice()
    {
        var off = new ShippingMethod { Name = "Free Shipping", MethodType = ShippingMethodType.FreeShipping, IsEnabled = false, HandlingFee = 2m };
        var lines = Line(1, 1m, 10m);
        var offered = Assert.Single(await RateAsync(Req(true, lines), off));
        Assert.Equal("Free Shipping", offered.Name);
        Assert.Equal(2m, offered.Rate); // PHP adds the method's handling fee
    }

    [Theory]
    [InlineData(null, true)]  // $120 gross clears the $100 minimum
    [InlineData(90, false)]   // $120 less a $30 discount = $90: PHP compares the post-coupon total
    public async Task Minimum_order_and_free_threshold_use_the_total_after_discounts(int? basis, bool offered)
    {
        var request = Req(false, Line(1, 1m, 120m)) with { MinimumOrderBasis = basis };
        var rates = await RateAsync(request,
            new ShippingMethod { Name = "Flat", MethodType = ShippingMethodType.FlatRate, FlatRate = 5m, MinimumOrderAmount = 100m },
            new ShippingMethod { Name = "Free", MethodType = ShippingMethodType.FreeShipping, FreeShippingThreshold = 100m });
        Assert.Equal(offered ? 2 : 0, rates.Count);
    }

    [Fact]
    public async Task Table_rate_by_price_ignores_the_discount_like_php_subtotal()
        => Assert.Equal(16m, Assert.Single(await RateAsync(Req(false, Line(1, 50m, 12m)) with { MinimumOrderBasis = 2m }, TableRate("Price"))).Rate);

    [Fact]
    public async Task Without_the_coupon_a_switched_off_free_method_stays_hidden()
        => Assert.Empty(await RateAsync(Req(false, Line(1, 1m, 10m)),
            new ShippingMethod { Name = "Free", MethodType = ShippingMethodType.FreeShipping, IsEnabled = false }));

    [Fact]
    public async Task Coupon_does_not_add_a_second_free_option()
        => Assert.Single(await RateAsync(Req(true, Line(1, 1m, 10m)), new ShippingMethod { Name = "Free", MethodType = ShippingMethodType.FreeShipping }));

    [Fact]
    public async Task Pickup_settings_come_from_its_one_row_and_are_never_a_delivery_option()
    {
        Assert.Empty(await RateAsync(Req(false, Line(1, 1m, 10m)), new ShippingMethod
        { Name = "Collect", MethodType = ShippingMethodType.Pickup, HandlingFee = 3m, MinimumOrderAmount = 25m, ShipToCountries = "US" }));

        await using var db = NewContext();
        var dto = await PickupMethodDto.LoadAsync(db, default);
        Assert.True(dto.Available);
        Assert.Equal("Collect", dto.Name);
        Assert.Equal(3m, dto.HandlingFee);
        Assert.Equal(25m, dto.MinimumOrderAmount);
        Assert.Equal(new[] { "US" }, dto.ShipToCountries);
        await Assert.ThrowsAsync<ConflictException>(() => new CreateShippingMethodCommandHandler(db)
            .Handle(new CreateShippingMethodCommand("Second", ShippingMethodType.Pickup), default));
    }

    [Fact]
    public async Task No_pickup_row_means_free_and_a_switched_off_row_withdraws_it()
    {
        await using var db = NewContext();
        Assert.True((await PickupMethodDto.LoadAsync(db, default)).Available);
        db.ShippingMethods.Add(new ShippingMethod { Name = "P", MethodType = ShippingMethodType.Pickup, IsEnabled = false });
        await db.SaveChangesAsync();
        Assert.False((await PickupMethodDto.LoadAsync(db, default)).Available);
        Assert.Empty(await new ListPickupStoresQueryHandler(db).Handle(new ListPickupStoresQuery(), default));
    }
}
