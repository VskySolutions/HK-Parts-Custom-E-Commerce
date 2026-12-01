using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Promotions;

/*
 * PHP parity (ecommcore PromoAdminController / EcommPromotion, admin "Coupons" at /echo/coupons).
 * One PHP coupon = one coupon-gated Discount (RequiresCoupon, scope CartTotal + condition sets) plus its
 * primary CouponCode (the oldest code of that discount), edited together on one form. The code carries the
 * global use limit ("Uses Per Coupon") and the free-shipping flag; the discount carries everything else.
 */

/// <summary>A row of the Promotions list: PHP columns ID, Name, Status, Code, plus dates, discount and uses.</summary>
public class PromotionListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? CouponCode { get; set; }
    public DateTime? StartDateUtc { get; set; }
    public DateTime? EndDateUtc { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal DiscountAmount { get; set; }
    public int TotalUses { get; set; }
    public int? UsesPerCoupon { get; set; }
}

/// <summary>A product chosen on the PHP product picker (SKU + name shown in the grid).</summary>
public class PromotionProductDto
{
    public Guid Id { get; set; }
    public string? Sku { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>The full PHP coupon form.</summary>
public class PromotionDto
{
    public Guid Id { get; set; }

    // Coupon Information
    public string Name { get; set; } = string.Empty;
    public string CouponCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? Description { get; set; }
    public DateTime? StartDateUtc { get; set; }
    public DateTime? EndDateUtc { get; set; }
    public bool FreeShipping { get; set; }
    public int? UsesPerCoupon { get; set; }
    public int? UsesPerCustomer { get; set; }
    public bool ApplyToShipping { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal? MinimumAmount { get; set; }

    // Coupon Conditions
    public List<Guid> CustomerGroupIds { get; set; } = new();
    public List<Guid> CategoryIds { get; set; } = new();
    public List<Guid> ManufacturerIds { get; set; } = new();
    public List<PromotionProductDto> Products { get; set; } = new();

    public int TotalUses { get; set; }

    public static PromotionDto From(Discount d, CouponCode? code, IReadOnlyList<PromotionProductDto> products) => new()
    {
        Id = d.Id,
        Name = d.Name,
        CouponCode = code?.Code ?? string.Empty,
        IsActive = d.IsActive,
        Description = d.Description,
        // Older coupons may keep their window on the code; the form moves it onto the discount when saved.
        StartDateUtc = d.StartDateUtc ?? code?.StartDateUtc,
        EndDateUtc = d.EndDateUtc ?? code?.EndDateUtc,
        FreeShipping = code?.FreeShipping ?? false,
        // A single-use code shows as 1 use, so saving the form keeps it to one use (Limited, max 1).
        UsesPerCoupon = code?.UsageType switch
        {
            CouponUsageType.Limited => code.MaxRedemptions,
            CouponUsageType.SingleUse => 1,
            _ => null,
        },
        UsesPerCustomer = d.UsesPerCustomer,
        ApplyToShipping = d.ApplyToShipping,
        DiscountType = d.Type,
        DiscountAmount = d.Value,
        MinimumAmount = d.MinimumOrderValue,
        CustomerGroupIds = d.CustomerGroups.Select(g => g.CustomerGroupId).ToList(),
        CategoryIds = d.Categories.Select(c => c.CategoryId).ToList(),
        ManufacturerIds = d.Manufacturers.Select(m => m.ManufacturerId).ToList(),
        Products = products.ToList(),
        TotalUses = code?.RedemptionCount ?? 0,
    };
}

/// <summary>A brand for the "Allowed For Selected Brands" list.</summary>
public record PromotionBrandOptionDto(Guid Id, string Name);
