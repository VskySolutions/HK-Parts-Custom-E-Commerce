namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A customer group a <see cref="Discount"/> is limited to (PHP "Allowed For Selected Customer Groups").
/// <see cref="RetailGroupId"/> (<see cref="Guid.Empty"/>) stands for guests and customers with no group, so the id
/// is a plain column with no FK.
/// </summary>
public class DiscountCustomerGroup
{
    public static readonly Guid RetailGroupId = Guid.Empty;

    public Guid DiscountId { get; set; }
    public Discount? Discount { get; set; }
    public Guid CustomerGroupId { get; set; }
}

/// <summary>A category a <see cref="Discount"/> is limited to (direct assignment, like PHP).</summary>
public class DiscountCategory
{
    public Guid DiscountId { get; set; }
    public Discount? Discount { get; set; }
    public Guid CategoryId { get; set; }
}

/// <summary>A brand (manufacturer) a <see cref="Discount"/> is limited to (PHP "Allowed For Selected Brands").</summary>
public class DiscountManufacturer
{
    public Guid DiscountId { get; set; }
    public Discount? Discount { get; set; }
    public Guid ManufacturerId { get; set; }
}

/// <summary>A product a <see cref="Discount"/> is limited to (PHP product picker); a variant counts as its product.</summary>
public class DiscountProduct
{
    public Guid DiscountId { get; set; }
    public Discount? Discount { get; set; }
    public Guid ProductId { get; set; }
}

/// <summary>
/// One use of a coupon on a placed order (PHP <c>ecomm_coupon_customer</c>). Counted against
/// <see cref="Discount.UsesPerCustomer"/> by customer account or by email.
/// </summary>
public class CouponRedemption
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiscountId { get; set; }
    public Guid? CouponCodeId { get; set; }
    public Guid? OrderId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? Email { get; set; }
    public DateTime RedeemedAtUtc { get; set; }
}
