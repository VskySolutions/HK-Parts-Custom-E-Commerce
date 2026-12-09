using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Features.CustomerGroups;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Customers;
using HKPartsEcommerce.Infrastructure.Pricing;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Customers;

/// <summary>
/// PHP default_customer_group parity: guests and group-less customers are treated as the default group; only one
/// default; the default cannot be deleted; product-level group prices; Retail-limited rules still reach them.
/// </summary>
public class CustomerGroupDefaultTests : CatalogTestBase
{
    private async Task ClearDefaultsAsync()
    {
        using var db = NewContext();
        await db.CustomerGroups.Where(g => g.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(g => g.IsDefault, false));
    }

    private async Task<CustomerGroupDto> CreateAsync(string name, bool isDefault = false, bool active = true)
    {
        using var db = NewContext();
        return await new CreateCustomerGroupCommandHandler(db).Handle(new CreateCustomerGroupCommand(
            $"{name} {Guid.NewGuid():N}", null, CustomerGroupPricingRuleType.None, IsActive: active, IsDefault: isDefault), default);
    }

    private CustomerGroupService Service(Guid? userId = null)
    {
        var db = NewContext();
        return new CustomerGroupService(db, new FakeCurrentUser { UserId = userId }, new PriceResolver(db, new FixedClock(DateTime.UtcNow)));
    }

    /// <summary>A user + customer; returns (userId, customerId).</summary>
    private async Task<(Guid UserId, Guid CustomerId)> SeedCustomerAsync(Guid? groupId)
    {
        using var db = NewContext();
        var tag = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Username = "u" + tag, Email = tag + "@test.local", PasswordHash = "x", EmailVerified = true, IsActive = true,
            Customer = new Customer { FirstName = "F", LastName = "L", CustomerGroupId = groupId },
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (user.Id, user.Customer!.Id);
    }

    [Fact]
    public async Task Guests_and_groupless_customers_resolve_to_the_default_group()
    {
        await ClearDefaultsAsync();
        Assert.Null(await Service().GetCurrentGroupIdAsync());

        var general = await CreateAsync("General", isDefault: true);
        var wholesale = await CreateAsync("Wholesale");

        Assert.Equal(general.Id, await Service().GetCurrentGroupIdAsync()); // guest

        var (plainUser, plainCustomer) = await SeedCustomerAsync(null);
        Assert.Equal(general.Id, await Service(plainUser).GetCurrentGroupIdAsync());
        Assert.Equal(general.Id, await Service().GetGroupIdForCustomerAsync(plainCustomer));

        var (wsUser, _) = await SeedCustomerAsync(wholesale.Id);
        Assert.Equal(wholesale.Id, await Service(wsUser).GetCurrentGroupIdAsync());

        // An inactive own group falls back to the default.
        using (var db = NewContext())
            await db.CustomerGroups.Where(g => g.Id == wholesale.Id).ExecuteUpdateAsync(s => s.SetProperty(g => g.IsActive, false));
        Assert.Equal(general.Id, await Service(wsUser).GetCurrentGroupIdAsync());
    }

    [Fact]
    public async Task Only_one_default_and_it_cannot_be_deleted()
    {
        await ClearDefaultsAsync();
        var first = await CreateAsync("First", isDefault: true);
        var second = await CreateAsync("Second", isDefault: true);

        using (var db = NewContext())
        {
            var defaults = await db.CustomerGroups.Where(g => g.IsDefault).Select(g => g.Id).ToListAsync();
            Assert.Equal(new[] { second.Id }, defaults);
        }

        using (var db = NewContext())
            await Assert.ThrowsAsync<ConflictException>(() => new DeleteCustomerGroupCommandHandler(db).Handle(new DeleteCustomerGroupCommand(second.Id), default));

        // Deleting a non-default group drops its members back to the default.
        var (_, customer) = await SeedCustomerAsync(first.Id);
        using (var db = NewContext())
            await new DeleteCustomerGroupCommandHandler(db).Handle(new DeleteCustomerGroupCommand(first.Id), default);
        Assert.Equal(second.Id, await Service().GetGroupIdForCustomerAsync(customer));

        var validator = new CreateCustomerGroupCommandValidator();
        Assert.False(validator.Validate(new CreateCustomerGroupCommand("X", null, CustomerGroupPricingRuleType.None, IsActive: false, IsDefault: true)).IsValid);
    }

    [Fact]
    public async Task Retail_limited_rules_match_default_group_members_but_not_other_groups()
    {
        await ClearDefaultsAsync();
        var general = await CreateAsync("General", isDefault: true);
        var wholesale = await CreateAsync("Wholesale");

        var guestIds = await Service().CurrentGroupMatchIdsAsync(default);
        Assert.Contains(general.Id, guestIds);
        Assert.Contains(DiscountCustomerGroup.RetailGroupId, guestIds);

        var (wsUser, _) = await SeedCustomerAsync(wholesale.Id);
        var wsIds = await Service(wsUser).CurrentGroupMatchIdsAsync(default);
        Assert.Contains(wholesale.Id, wsIds);
        Assert.DoesNotContain(DiscountCustomerGroup.RetailGroupId, wsIds);
    }

    [Fact]
    public async Task Product_group_prices_replace_and_read_back()
    {
        var wholesale = await CreateAsync("Wholesale");
        var productId = SeedProduct(p => p.Price = 100m);

        using (var db = NewContext())
        {
            var rows = await new SetProductGroupPricesCommandHandler(db).Handle(new SetProductGroupPricesCommand(productId,
                new List<ProductGroupPriceInput> { new(wholesale.Id, null, 80.555m) }), default);
            var row = Assert.Single(rows);
            Assert.Equal(80.56m, row.Price);
            Assert.False(row.GroupUsesFixedPrices); // the group's rule is None, so the editor warns
        }

        using (var db = NewContext())
        {
            var rows = await new SetProductGroupPricesCommandHandler(db).Handle(new SetProductGroupPricesCommand(productId, new()), default);
            Assert.Empty(rows);
        }

        var dup = new SetProductGroupPricesCommandValidator().Validate(new SetProductGroupPricesCommand(productId,
            new List<ProductGroupPriceInput> { new(wholesale.Id, null, 1m), new(wholesale.Id, null, 2m) }));
        Assert.False(dup.IsValid);
    }
}
