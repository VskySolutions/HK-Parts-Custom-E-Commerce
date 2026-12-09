using HKPartsEcommerce.Application.Common.Extensions;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Infrastructure.Pricing;

/// <summary>
/// Validates and redeems coupon codes (REQ-PRP-002), with the checks and messages of the PHP site
/// (<c>EcommPromotion::validateCouponCode</c>): the code and its discount must be active and in their window, the
/// global use limit not reached, and — for a shopper — the cart must meet the minimum amount, the shopper must be
/// in an allowed customer group and must not have used it the maximum number of times. Redemption records a use,
/// marks single-use codes spent, and logs who used it.
/// </summary>
public class CouponService : ICouponService
{
    // PHP messages, word for word.
    public const string NotApplicable = "The provided code does not apply to your order or is no longer active";
    public const string NoLongerActive = "The code you provided is no longer active";
    public const string MaxUsesReached = "The code you provided has reached the maximum number of uses allowed";
    public const string CustomerMaxUses = "You have already used this code the maximum number of allowed uses";
    public const string GroupNotAllowed = "You are not allowed to use the provided code";

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService? _current;
    private readonly ICustomerGroupService? _groups;

    public CouponService(IApplicationDbContext db, ICurrentUserService? current = null, ICustomerGroupService? groups = null)
    {
        _db = db;
        _current = current;
        _groups = groups;
    }

    public Task<CouponValidationResult> ValidateAsync(string code, CancellationToken ct = default) =>
        ValidateCoreAsync(code, null, ct);

    public Task<CouponValidationResult> ValidateAsync(string code, CouponCheckContext context, CancellationToken ct = default) =>
        ValidateCoreAsync(code, context, ct);

    private async Task<CouponValidationResult> ValidateCoreAsync(string code, CouponCheckContext? context, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Fail("A coupon code is required.");

        var normalized = code.Trim();
        var coupon = await _db.CouponCodes
            .AsNoTracking()
            .Include(c => c.Discount!).ThenInclude(d => d.CustomerGroups)
            .FirstOrDefaultAsync(c => c.Code == normalized, ct);

        if (coupon is null || coupon.Discount is null)
            return Fail(NotApplicable);
        var discount = coupon.Discount;
        if (!coupon.IsActive || !discount.IsActive)
            return Fail(NoLongerActive);

        // Minimum amount comes first, as on the PHP site.
        if (context is not null && discount.MinimumOrderValue is decimal min && min > 0m && context.Subtotal < min)
            return Fail($"In order to use this code you must have at least {min.ToString("C2", CultureInfo.GetCultureInfo("en-US"))} in your cart");

        // The code and its discount each may carry a window; the narrower one applies.
        var now = DateTime.UtcNow;
        var start = Later(coupon.StartDateUtc, discount.StartDateUtc);
        var end = Earlier(coupon.EndDateUtc, discount.EndDateUtc);
        if (start is DateTime s && s > now)
            return Fail($"The code you provided cannot be used until {FormatDate(s)}");
        if (end is DateTime e && e < now)
            return Fail($"The code you provided expired on {FormatDate(e)}");

        if (IsExhausted(coupon))
            return Fail(MaxUsesReached);

        if (context is not null)
        {
            var customerId = await CurrentCustomerIdAsync(ct);
            var email = FirstNonEmpty(context.Email, _current?.Email);

            if (discount.UsesPerCustomer is int perCustomer && (customerId is not null || email is not null))
            {
                var used = await _db.CouponRedemptions.AsNoTracking()
                    .CountAsync(r => r.DiscountId == discount.Id
                        && ((customerId != null && r.CustomerId == customerId) || (email != null && r.Email == email)), ct);
                if (used >= perCustomer)
                    return Fail(CustomerMaxUses);
            }

            if (discount.CustomerGroups.Count > 0)
            {
                var groupIds = await _groups.CurrentGroupMatchIdsAsync(ct);
                if (discount.CustomerGroups.All(g => !groupIds.Contains(g.CustomerGroupId)))
                    return Fail(GroupNotAllowed);
            }
        }

        return new CouponValidationResult(true, coupon.DiscountId, null, coupon.FreeShipping);
    }

    public Task RedeemAsync(string code, CancellationToken ct = default) => RedeemCoreAsync(code, null, ct);

    public Task RedeemAsync(string code, CouponRedemptionInfo usage, CancellationToken ct = default) => RedeemCoreAsync(code, usage, ct);

    private async Task RedeemCoreAsync(string code, CouponRedemptionInfo? usage, CancellationToken ct)
    {
        var normalized = (code ?? string.Empty).Trim();
        var coupon = await _db.CouponCodes
            .FirstOrDefaultAsync(c => c.Code == normalized, ct)
            ?? throw new NotFoundException(nameof(CouponCode), code ?? string.Empty);

        // Once per order: a repeated finalize must not count the use twice.
        if (usage is not null && await _db.CouponRedemptions.AnyAsync(r => r.OrderId == usage.OrderId && r.DiscountId == coupon.DiscountId, ct))
            return;

        coupon.RedemptionCount += 1;

        // Single-use codes are spent after their first redemption (AC-PRP-002.4).
        if (coupon.UsageType == CouponUsageType.SingleUse)
            coupon.IsActive = false;

        _db.CouponRedemptions.Add(new CouponRedemption
        {
            DiscountId = coupon.DiscountId,
            CouponCodeId = coupon.Id,
            OrderId = usage?.OrderId,
            CustomerId = usage?.CustomerId,
            Email = string.IsNullOrWhiteSpace(usage?.Email) ? null : usage!.Email!.Trim(),
            RedeemedAtUtc = DateTime.UtcNow,
        });

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Whether the code's usage policy leaves no further redemptions available.</summary>
    private static bool IsExhausted(CouponCode coupon) => coupon.UsageType switch
    {
        CouponUsageType.SingleUse => coupon.RedemptionCount >= 1,
        CouponUsageType.Limited => coupon.RedemptionCount >= (coupon.MaxRedemptions ?? 0),
        CouponUsageType.Unlimited => false,
        _ => true,
    };

    private async Task<Guid?> CurrentCustomerIdAsync(CancellationToken ct)
    {
        if (_current?.UserId is not Guid userId)
            return null;
        return await _db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId).Select(c => (Guid?)c.Id).FirstOrDefaultAsync(ct);
    }

    private static CouponValidationResult Fail(string message) => new(false, null, message);

    private static DateTime? Later(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : (a > b ? a : b);
    private static DateTime? Earlier(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : (a < b ? a : b);

    private static string FormatDate(DateTime utc) => utc.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
}
