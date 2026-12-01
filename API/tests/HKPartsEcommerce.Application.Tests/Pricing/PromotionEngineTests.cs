using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Pricing;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Pricing;

/// <summary>
/// PHP coupon parity (EcommPromotion): condition sets (category AND brand AND product), customer groups,
/// "Apply Discount to Shipping Cost?", and the coupon messages for groups and per-customer limits.
/// </summary>
public class PromotionEngineTests : CatalogTestBase
{
    private sealed class FakeGroups : ICustomerGroupService
    {
        private readonly Guid? _group;
        public FakeGroups(Guid? group) => _group = group;
        public Task<Guid?> GetCurrentGroupIdAsync(CancellationToken ct = default) => Task.FromResult(_group);
        public Task<Guid?> GetGroupIdForCustomerAsync(Guid customerId, CancellationToken ct = default) => Task.FromResult(_group);
        public Task<decimal> ResolvePriceAsync(Guid productId, Guid? variantId, decimal basePrice, Guid? groupId, CancellationToken ct = default) =>
            Task.FromResult(basePrice);
        public Task<IReadOnlyDictionary<GroupPriceKey, decimal>> ResolvePricesAsync(
            IReadOnlyCollection<GroupPriceRequest> items, Guid? groupId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<GroupPriceKey, decimal>>(items.ToDictionary(i => new GroupPriceKey(i.ProductId, i.VariantId), i => i.BasePrice));
    }

    private sealed class FakeUser : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? Email => null;
        public bool IsAuthenticated => false;
        public IReadOnlyCollection<string> Roles => Array.Empty<string>();
        public bool IsInRole(string role) => false;
        public string? CorrelationId => null;
        public string? IpAddress => null;
    }

    private (Guid DiscountId, string Code) SeedPromotion(Action<Discount>? configure = null, decimal value = 10m)
    {
        using var db = NewContext();
        var d = new Discount
        {
            Name = "Promo",
            Scope = DiscountScope.CartTotal,
            Type = DiscountType.Percentage,
            Value = value,
            IsActive = true,
            RequiresCoupon = true,
        };
        configure?.Invoke(d);
        var code = "PROMO" + Guid.NewGuid().ToString("N")[..8];
        d.CouponCodes.Add(new CouponCode { Code = code, UsageType = CouponUsageType.Unlimited, IsActive = true });
        db.Discounts.Add(d);
        db.SaveChanges();
        return (d.Id, code);
    }

    [Fact]
    public async Task Brand_and_category_conditions_limit_the_discount_to_matching_lines()
    {
        var brand = SeedManufacturer("HK");
        var category = SeedCategory("MP5");
        var hkPart = SeedProduct(p => p.ManufacturerId = brand);
        var otherPart = SeedProduct();
        var (id, _) = SeedPromotion(d =>
        {
            d.Manufacturers.Add(new DiscountManufacturer { ManufacturerId = brand });
            d.Categories.Add(new DiscountCategory { CategoryId = category });
        });

        var lines = new List<DiscountCartLine>
        {
            new(hkPart, new List<Guid> { category }, 100m, 1),
            new(otherPart, new List<Guid> { category }, 50m, 1),  // right category, wrong brand
        };
        var result = await new DiscountService(NewContext()).EvaluateAsync(lines, 150m, new[] { id });

        Assert.Equal(10m, result.TotalDiscount); // 10% of the HK line only
        Assert.Equal(10m, result.LineDiscounts[0]);
        Assert.Equal(0m, result.LineDiscounts[1]);
    }

    [Fact]
    public async Task Product_condition_limits_the_discount_to_selected_products()
    {
        var chosen = SeedProduct();
        var other = SeedProduct();
        var (id, _) = SeedPromotion(d => d.Products.Add(new DiscountProduct { ProductId = chosen }), value: 20m);

        var lines = new List<DiscountCartLine> { new(chosen, new List<Guid>(), 40m, 1), new(other, new List<Guid>(), 60m, 1) };
        var result = await new DiscountService(NewContext()).EvaluateAsync(lines, 100m, new[] { id });

        Assert.Equal(8m, result.TotalDiscount);
    }

    [Fact]
    public async Task Group_limited_discount_skips_shoppers_outside_the_group()
    {
        var dealers = Guid.NewGuid();
        var (id, _) = SeedPromotion(d => d.CustomerGroups.Add(new DiscountCustomerGroup { CustomerGroupId = dealers }));
        var lines = new List<DiscountCartLine> { new(Guid.NewGuid(), new List<Guid>(), 100m, 1) };

        var retail = await new DiscountService(NewContext(), new FakeGroups(null)).EvaluateAsync(lines, 100m, new[] { id });
        var dealer = await new DiscountService(NewContext(), new FakeGroups(dealers)).EvaluateAsync(lines, 100m, new[] { id });

        Assert.Equal(0m, retail.TotalDiscount);
        Assert.Equal(10m, dealer.TotalDiscount);
    }

    [Fact]
    public async Task Apply_to_shipping_takes_the_percentage_off_shipping_too()
    {
        var (id, _) = SeedPromotion(d => d.ApplyToShipping = true);
        var svc = new DiscountService(NewContext());
        var lines = new List<DiscountCartLine> { new(Guid.NewGuid(), new List<Guid>(), 100m, 1) };

        var result = await svc.EvaluateAsync(lines, 100m, new[] { id });
        result = await svc.ApplyToShippingAsync(result, shippingTotal: 20m, subtotal: 100m);

        Assert.Equal(2m, result.ShippingDiscount);  // 10% of $20 shipping
        Assert.Equal(12m, result.TotalDiscount);    // $10 merchandise + $2 shipping
        Assert.Equal(12m, Assert.Single(result.Applied).Amount);
    }

    [Fact]
    public async Task Coupon_rejects_a_shopper_outside_the_group_with_the_PHP_message()
    {
        var (_, code) = SeedPromotion(d => d.CustomerGroups.Add(new DiscountCustomerGroup { CustomerGroupId = Guid.NewGuid() }));
        var coupons = new CouponService(NewContext(), new FakeUser(), new FakeGroups(null));

        var result = await coupons.ValidateAsync(code, new CouponCheckContext(100m, "a@example.com"));

        Assert.False(result.IsValid);
        Assert.Equal(CouponService.GroupNotAllowed, result.Error);
    }

    [Fact]
    public async Task Coupon_enforces_uses_per_customer_by_email()
    {
        var (discountId, code) = SeedPromotion(d => d.UsesPerCustomer = 1);
        var coupons = new CouponService(NewContext(), new FakeUser(), new FakeGroups(null));

        Assert.True((await coupons.ValidateAsync(code, new CouponCheckContext(100m, "buyer@example.com"))).IsValid);
        await coupons.RedeemAsync(code, new CouponRedemptionInfo(Guid.NewGuid(), null, "buyer@example.com"));

        var again = await new CouponService(NewContext(), new FakeUser(), new FakeGroups(null))
            .ValidateAsync(code, new CouponCheckContext(100m, "buyer@example.com"));
        var someoneElse = await new CouponService(NewContext(), new FakeUser(), new FakeGroups(null))
            .ValidateAsync(code, new CouponCheckContext(100m, "other@example.com"));

        Assert.False(again.IsValid);
        Assert.Equal(CouponService.CustomerMaxUses, again.Error);
        Assert.True(someoneElse.IsValid);
        Assert.Equal(discountId, someoneElse.DiscountId);
    }

    [Fact]
    public async Task Coupon_below_the_minimum_amount_names_the_minimum()
    {
        var (_, code) = SeedPromotion(d => d.MinimumOrderValue = 50m);
        var coupons = new CouponService(NewContext(), new FakeUser(), new FakeGroups(null));

        var result = await coupons.ValidateAsync(code, new CouponCheckContext(20m));

        Assert.False(result.IsValid);
        Assert.Equal("In order to use this code you must have at least $50.00 in your cart", result.Error);
    }
}
