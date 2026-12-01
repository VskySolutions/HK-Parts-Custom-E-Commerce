namespace HKPartsEcommerce.Application.Common.Models;

/// <summary>
/// Outcome of validating a coupon code for redemption (REQ-PRP-002). When <see cref="IsValid"/> is
/// <c>true</c>, <see cref="DiscountId"/> identifies the discount the code unlocks; otherwise
/// <see cref="Error"/> explains why the code was rejected.
/// </summary>
public record CouponValidationResult(bool IsValid, Guid? DiscountId, string? Error, bool FreeShipping = false);

/// <summary>
/// What a coupon is checked against beyond the code itself (PHP <c>EcommPromotion::validateCouponCode</c>): the
/// cart subtotal for the minimum amount, and the checkout email for "uses per customer" (a guest is counted by
/// email; a signed-in shopper also by account). The shopper's group and account are resolved by the service.
/// </summary>
public record CouponCheckContext(decimal Subtotal, string? Email = null);

/// <summary>The placed order a coupon was used on, for the per-customer usage log.</summary>
public record CouponRedemptionInfo(Guid OrderId, Guid? CustomerId, string? Email);
