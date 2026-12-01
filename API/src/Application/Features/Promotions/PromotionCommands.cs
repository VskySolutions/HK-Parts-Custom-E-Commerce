using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Promotions;

/// <summary>The PHP coupon form fields shared by create and update.</summary>
public interface IPromotionInput
{
    string Name { get; }
    string CouponCode { get; }
    bool IsActive { get; }
    string? Description { get; }
    DateTime? StartDateUtc { get; }
    DateTime? EndDateUtc { get; }
    bool FreeShipping { get; }
    int? UsesPerCoupon { get; }
    int? UsesPerCustomer { get; }
    bool ApplyToShipping { get; }
    DiscountType DiscountType { get; }
    decimal DiscountAmount { get; }
    decimal? MinimumAmount { get; }
    List<Guid>? CustomerGroupIds { get; }
    List<Guid>? CategoryIds { get; }
    List<Guid>? ManufacturerIds { get; }
    List<Guid>? ProductIds { get; }
}

public record CreatePromotionCommand(
    string Name, string CouponCode, bool IsActive, string? Description,
    DateTime? StartDateUtc, DateTime? EndDateUtc, bool FreeShipping,
    int? UsesPerCoupon, int? UsesPerCustomer, bool ApplyToShipping,
    DiscountType DiscountType, decimal DiscountAmount, decimal? MinimumAmount,
    List<Guid>? CustomerGroupIds, List<Guid>? CategoryIds, List<Guid>? ManufacturerIds, List<Guid>? ProductIds)
    : IRequest<PromotionDto>, IPromotionInput;

public record UpdatePromotionCommand(
    Guid Id,
    string Name, string CouponCode, bool IsActive, string? Description,
    DateTime? StartDateUtc, DateTime? EndDateUtc, bool FreeShipping,
    int? UsesPerCoupon, int? UsesPerCustomer, bool ApplyToShipping,
    DiscountType DiscountType, decimal DiscountAmount, decimal? MinimumAmount,
    List<Guid>? CustomerGroupIds, List<Guid>? CategoryIds, List<Guid>? ManufacturerIds, List<Guid>? ProductIds)
    : IRequest<PromotionDto>, IPromotionInput;

public record DeletePromotionCommand(Guid Id) : IRequest;

/// <summary>PHP <c>CouponAddRequest</c>: name, code (unique), status and at least one customer group are required.</summary>
public abstract class PromotionInputValidator<T> : AbstractValidator<T> where T : IPromotionInput
{
    protected PromotionInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.").MaximumLength(150);
        RuleFor(x => x.CouponCode).NotEmpty().WithMessage("Coupon code is required.").MaximumLength(64);
        RuleFor(x => x.DiscountType).IsInEnum();
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DiscountAmount).LessThanOrEqualTo(100)
            .When(x => x.DiscountType == DiscountType.Percentage)
            .WithMessage("A percent discount cannot exceed 100.");
        RuleFor(x => x.MinimumAmount).GreaterThanOrEqualTo(0).When(x => x.MinimumAmount.HasValue);
        RuleFor(x => x.UsesPerCoupon).GreaterThan(0).When(x => x.UsesPerCoupon.HasValue);
        RuleFor(x => x.UsesPerCustomer).GreaterThan(0).When(x => x.UsesPerCustomer.HasValue);
        RuleFor(x => x.EndDateUtc).GreaterThanOrEqualTo(x => x.StartDateUtc!.Value)
            .When(x => x.StartDateUtc.HasValue && x.EndDateUtc.HasValue)
            .WithMessage("End date must be on or after the start date.");
        RuleFor(x => x.CustomerGroupIds)
            .Must(ids => ids is { Count: > 0 }).WithMessage("Select at least one customer group.");
    }
}

public class CreatePromotionValidator : PromotionInputValidator<CreatePromotionCommand> { }

public class UpdatePromotionValidator : PromotionInputValidator<UpdatePromotionCommand>
{
    public UpdatePromotionValidator() => RuleFor(x => x.Id).NotEmpty();
}

public class CreatePromotionHandler : IRequestHandler<CreatePromotionCommand, PromotionDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _sender;

    public CreatePromotionHandler(IApplicationDbContext db, ISender sender)
    {
        _db = db;
        _sender = sender;
    }

    public async Task<PromotionDto> Handle(CreatePromotionCommand request, CancellationToken ct)
    {
        await PromotionWriter.EnsureCodeFreeAsync(_db, request.CouponCode, null, ct);
        await PromotionWriter.EnsureLookupsExistAsync(_db, request, ct);

        var discount = new Discount { Scope = DiscountScope.CartTotal, RequiresCoupon = true, IsExclusive = false };
        var code = new CouponCode();
        PromotionWriter.Apply(discount, code, request);
        discount.CouponCodes.Add(code);

        _db.Discounts.Add(discount);
        await _db.SaveChangesAsync(ct);
        return await _sender.Send(new GetPromotionQuery(discount.Id), ct);
    }
}

public class UpdatePromotionHandler : IRequestHandler<UpdatePromotionCommand, PromotionDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _sender;

    public UpdatePromotionHandler(IApplicationDbContext db, ISender sender)
    {
        _db = db;
        _sender = sender;
    }

    public async Task<PromotionDto> Handle(UpdatePromotionCommand request, CancellationToken ct)
    {
        var discount = await _db.Discounts
            .Include(d => d.CouponCodes)
            .Include(d => d.CustomerGroups)
            .Include(d => d.Categories)
            .Include(d => d.Manufacturers)
            .Include(d => d.Products)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.Id == request.Id && d.RequiresCoupon, ct)
            ?? throw new NotFoundException("Promotion", request.Id);

        var code = PromotionWriter.PrimaryCode(discount.CouponCodes);
        await PromotionWriter.EnsureCodeFreeAsync(_db, request.CouponCode, code?.Id, ct);
        await PromotionWriter.EnsureLookupsExistAsync(_db, request, ct);

        if (code is null)
        {
            code = new CouponCode();
            discount.CouponCodes.Add(code);
        }
        PromotionWriter.Apply(discount, code, request);

        await _db.SaveChangesAsync(ct);
        return await _sender.Send(new GetPromotionQuery(discount.Id), ct);
    }
}

/// <summary>Deletes the coupon and its codes (soft delete); the usage log is kept for reporting.</summary>
public class DeletePromotionHandler : IRequestHandler<DeletePromotionCommand>
{
    private readonly IApplicationDbContext _db;

    public DeletePromotionHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeletePromotionCommand request, CancellationToken ct)
    {
        var discount = await _db.Discounts.Include(d => d.CouponCodes)
            .FirstOrDefaultAsync(d => d.Id == request.Id && d.RequiresCoupon, ct);
        if (discount is null)
            return;

        foreach (var code in discount.CouponCodes.ToList())
            _db.CouponCodes.Remove(code);
        _db.Discounts.Remove(discount);
        await _db.SaveChangesAsync(ct);
    }
}

internal static class PromotionWriter
{
    /// <summary>The code the form edits: the discount's oldest code.</summary>
    public static CouponCode? PrimaryCode(IEnumerable<CouponCode> codes) =>
        codes.OrderBy(c => c.CreatedOnUtc).ThenBy(c => c.Id).FirstOrDefault();

    /// <summary>PHP <c>coupon_exists</c>: a code may be used by one coupon only.</summary>
    public static async Task EnsureCodeFreeAsync(IApplicationDbContext db, string code, Guid? ownCodeId, CancellationToken ct)
    {
        var trimmed = code.Trim();
        if (await db.CouponCodes.AsNoTracking().AnyAsync(c => c.Code == trimmed && c.Id != ownCodeId, ct))
            throw new ConflictException($"The coupon code '{trimmed}' is already in use.");
    }

    public static async Task EnsureLookupsExistAsync(IApplicationDbContext db, IPromotionInput input, CancellationToken ct)
    {
        var groups = Distinct(input.CustomerGroupIds).Where(id => id != DiscountCustomerGroup.RetailGroupId).ToList();
        if (groups.Count > 0 && await db.CustomerGroups.AsNoTracking().CountAsync(g => groups.Contains(g.Id), ct) != groups.Count)
            throw new ConflictException("One or more customer groups do not exist.");
        var categories = Distinct(input.CategoryIds);
        if (categories.Count > 0 && await db.Categories.AsNoTracking().CountAsync(c => categories.Contains(c.Id), ct) != categories.Count)
            throw new ConflictException("One or more categories do not exist.");
        var brands = Distinct(input.ManufacturerIds);
        if (brands.Count > 0 && await db.Manufacturers.AsNoTracking().CountAsync(m => brands.Contains(m.Id), ct) != brands.Count)
            throw new ConflictException("One or more brands do not exist.");
        var products = Distinct(input.ProductIds);
        if (products.Count > 0 && await db.Products.AsNoTracking().CountAsync(p => products.Contains(p.Id), ct) != products.Count)
            throw new ConflictException("One or more products do not exist.");
    }

    public static void Apply(Discount d, CouponCode code, IPromotionInput input)
    {
        d.Name = input.Name.Trim();
        d.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        d.IsActive = input.IsActive;
        d.Type = input.DiscountType;
        d.Value = input.DiscountAmount;
        d.StartDateUtc = input.StartDateUtc;
        d.EndDateUtc = input.EndDateUtc;
        d.MinimumOrderValue = input.MinimumAmount is decimal min && min > 0m ? min : null;
        d.UsesPerCustomer = input.UsesPerCustomer;
        d.ApplyToShipping = input.ApplyToShipping;
        d.RequiresCoupon = true;

        Sync(d.CustomerGroups, Distinct(input.CustomerGroupIds), x => x.CustomerGroupId,
            id => new DiscountCustomerGroup { DiscountId = d.Id, CustomerGroupId = id });
        Sync(d.Categories, Distinct(input.CategoryIds), x => x.CategoryId,
            id => new DiscountCategory { DiscountId = d.Id, CategoryId = id });
        Sync(d.Manufacturers, Distinct(input.ManufacturerIds), x => x.ManufacturerId,
            id => new DiscountManufacturer { DiscountId = d.Id, ManufacturerId = id });
        Sync(d.Products, Distinct(input.ProductIds), x => x.ProductId,
            id => new DiscountProduct { DiscountId = d.Id, ProductId = id });

        // The dates live on the discount; the code only carries the global limit and free shipping.
        code.Code = input.CouponCode.Trim();
        code.IsActive = input.IsActive;
        code.FreeShipping = input.FreeShipping;
        code.UsageType = input.UsesPerCoupon.HasValue ? CouponUsageType.Limited : CouponUsageType.Unlimited;
        code.MaxRedemptions = input.UsesPerCoupon;
        code.StartDateUtc = null;
        code.EndDateUtc = null;
    }

    private static List<Guid> Distinct(List<Guid>? ids) => (ids ?? new List<Guid>()).Distinct().ToList();

    private static void Sync<T>(ICollection<T> set, List<Guid> wanted, Func<T, Guid> key, Func<Guid, T> create)
    {
        foreach (var stale in set.Where(x => !wanted.Contains(key(x))).ToList())
            set.Remove(stale);
        foreach (var id in wanted.Where(id => set.All(x => key(x) != id)))
            set.Add(create(id));
    }
}
