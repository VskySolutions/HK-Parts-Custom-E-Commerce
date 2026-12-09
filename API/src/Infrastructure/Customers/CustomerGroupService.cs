using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Customers;

/// <summary>
/// Customer-group membership lookup plus the price funnel every storefront/cart/checkout path calls
/// (REQ-CUS-003, AC-CUS-003.5).
/// <para>
/// Price resolution is delegated to <see cref="IPriceResolver"/>, which layers the group price (None / fixed
/// group price / percentage), an active sale price, and pre-calculated price rules — so a shopper sees the same
/// price while browsing, in the cart and at checkout. Inactive and soft-deleted groups price as retail.
/// </para>
/// </summary>
public class CustomerGroupService : ICustomerGroupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly IPriceResolver _prices;

    public CustomerGroupService(IApplicationDbContext db, ICurrentUserService current, IPriceResolver prices)
    {
        _db = db;
        _current = current;
        _prices = prices;
    }

    public async Task<Guid?> GetCurrentGroupIdAsync(CancellationToken cancellationToken = default)
    {
        if (_current.UserId is not Guid userId)
            return await GetDefaultGroupIdAsync(cancellationToken);

        return await OwnActiveGroupAsync(_db.Customers.Where(c => c.UserId == userId), cancellationToken)
            ?? await GetDefaultGroupIdAsync(cancellationToken);
    }

    public async Task<Guid?> GetGroupIdForCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        return await OwnActiveGroupAsync(_db.Customers.Where(c => c.Id == customerId), cancellationToken)
            ?? await GetDefaultGroupIdAsync(cancellationToken);
    }

    public async Task<Guid?> GetDefaultGroupIdAsync(CancellationToken cancellationToken = default)
    {
        // CustomerGroups has a soft-delete query filter, so deleted groups never match.
        return await _db.CustomerGroups
            .AsNoTracking()
            .Where(g => g.IsDefault && g.IsActive)
            .Select(g => (Guid?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // The customer's own group, only while it is active (an inactive or deleted group falls back to the default).
    private async Task<Guid?> OwnActiveGroupAsync(IQueryable<Domain.Entities.Customer> customer, CancellationToken ct)
    {
        return await customer
            .AsNoTracking()
            .Where(c => c.CustomerGroupId != null)
            .Join(_db.CustomerGroups.AsNoTracking().Where(g => g.IsActive), c => c.CustomerGroupId, g => (Guid?)g.Id, (c, g) => (Guid?)g.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<decimal> ResolvePriceAsync(
        Guid productId, Guid? variantId, decimal basePrice, Guid? groupId, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolvePricesAsync(
            new[] { new GroupPriceRequest(productId, variantId, basePrice) }, groupId, cancellationToken);

        return resolved.TryGetValue(new GroupPriceKey(productId, variantId), out var price) ? price : basePrice;
    }

    public async Task<IReadOnlyDictionary<GroupPriceKey, decimal>> ResolvePricesAsync(
        IReadOnlyCollection<GroupPriceRequest> items, Guid? groupId, CancellationToken cancellationToken = default)
    {
        // No store context on the storefront today: rules of every store apply (see IPriceResolver).
        var resolved = await _prices.GetPricesAsync(items, groupId, storeId: null, cancellationToken: cancellationToken);
        return resolved.ToDictionary(kv => kv.Key, kv => kv.Value.FinalPrice);
    }
}
