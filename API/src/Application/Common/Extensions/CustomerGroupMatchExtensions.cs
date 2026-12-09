using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Common.Extensions;

public static class CustomerGroupMatchExtensions
{
    /// <summary>
    /// The group ids a "limited to customer groups" rule (coupons, discounts) should accept for the current shopper:
    /// their effective group, plus the Retail sentinel (<see cref="DiscountCustomerGroup.RetailGroupId"/>) when they
    /// have no group or are only in the default group, since Retail has always meant guests and group-less customers.
    /// </summary>
    public static async Task<IReadOnlySet<Guid>> CurrentGroupMatchIdsAsync(this ICustomerGroupService? groups, CancellationToken ct)
    {
        var ids = new HashSet<Guid>();
        if (groups is null)
        {
            ids.Add(DiscountCustomerGroup.RetailGroupId);
            return ids;
        }

        var effective = await groups.GetCurrentGroupIdAsync(ct);
        if (effective is not Guid id)
        {
            ids.Add(DiscountCustomerGroup.RetailGroupId);
            return ids;
        }

        ids.Add(id);
        if (await groups.GetDefaultGroupIdAsync(ct) == id)
            ids.Add(DiscountCustomerGroup.RetailGroupId);
        return ids;
    }
}
