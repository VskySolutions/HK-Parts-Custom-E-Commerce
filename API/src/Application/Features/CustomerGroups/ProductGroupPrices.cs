using FluentValidation;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HKPartsEcommerce.Application.Features.CustomerGroups;

/// <summary>
/// One product's fixed group prices, for the product editor's "Group Pricing" table (PHP product pricing tab,
/// ecomm_product_price_group). <see cref="ProductGroupPriceDto.GroupUsesFixedPrices"/> flags groups whose pricing
/// rule is not "Fixed group price", where the row is stored but not used until the rule is switched.
/// </summary>
public record GetProductGroupPricesQuery(Guid ProductId) : IRequest<List<ProductGroupPriceDto>>;

/// <summary>Replaces every group price of one product (all groups, product- and variant-level rows).</summary>
public record SetProductGroupPricesCommand(Guid ProductId, List<ProductGroupPriceInput> Prices) : IRequest<List<ProductGroupPriceDto>>;

public record ProductGroupPriceInput(Guid CustomerGroupId, Guid? ProductVariantId, decimal Price);

public class ProductGroupPriceDto
{
    public Guid Id { get; set; }
    public Guid CustomerGroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public Guid? ProductVariantId { get; set; }
    public string? VariantName { get; set; }
    public decimal Price { get; set; }
    public bool GroupUsesFixedPrices { get; set; }
}

public class GetProductGroupPricesQueryHandler : IRequestHandler<GetProductGroupPricesQuery, List<ProductGroupPriceDto>>
{
    private readonly IApplicationDbContext _db;
    public GetProductGroupPricesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ProductGroupPriceDto>> Handle(GetProductGroupPricesQuery request, CancellationToken cancellationToken)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            throw new NotFoundException(nameof(Product), request.ProductId);
        return await ProductGroupPriceReader.ReadAsync(_db, request.ProductId, cancellationToken);
    }
}

public class SetProductGroupPricesCommandValidator : AbstractValidator<SetProductGroupPricesCommand>
{
    public SetProductGroupPricesCommandValidator()
    {
        RuleFor(x => x.Prices).NotNull();
        RuleForEach(x => x.Prices).ChildRules(p =>
        {
            p.RuleFor(x => x.CustomerGroupId).NotEmpty();
            p.RuleFor(x => x.Price).GreaterThanOrEqualTo(0).WithMessage("A group price cannot be negative.");
        });
        RuleFor(x => x.Prices)
            .Must(list => list == null || list.GroupBy(p => (p.CustomerGroupId, p.ProductVariantId)).All(g => g.Count() == 1))
            .WithMessage("Each group can have only one price per product / variant.");
    }
}

public class SetProductGroupPricesCommandHandler : IRequestHandler<SetProductGroupPricesCommand, List<ProductGroupPriceDto>>
{
    private readonly IApplicationDbContext _db;
    public SetProductGroupPricesCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ProductGroupPriceDto>> Handle(SetProductGroupPricesCommand request, CancellationToken cancellationToken)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            throw new NotFoundException(nameof(Product), request.ProductId);

        var groupIds = request.Prices.Select(p => p.CustomerGroupId).Distinct().ToList();
        var known = await _db.CustomerGroups.Where(g => groupIds.Contains(g.Id)).Select(g => g.Id).ToListAsync(cancellationToken);
        var missing = groupIds.Except(known).ToList();
        if (missing.Count > 0)
            throw new NotFoundException(nameof(CustomerGroup), missing[0]);

        var variantIds = request.Prices.Where(p => p.ProductVariantId != null).Select(p => p.ProductVariantId!.Value).Distinct().ToList();
        if (variantIds.Count > 0)
        {
            var own = await _db.ProductVariants.Where(v => v.ProductId == request.ProductId && variantIds.Contains(v.Id))
                .Select(v => v.Id).ToListAsync(cancellationToken);
            var foreign = variantIds.Except(own).ToList();
            if (foreign.Count > 0)
                throw new NotFoundException(nameof(ProductVariant), foreign[0]);
        }

        var existing = await _db.CustomerGroupPrices.Where(p => p.ProductId == request.ProductId).ToListAsync(cancellationToken);
        _db.CustomerGroupPrices.RemoveRange(existing);
        foreach (var p in request.Prices)
        {
            _db.CustomerGroupPrices.Add(new CustomerGroupPrice
            {
                CustomerGroupId = p.CustomerGroupId,
                ProductId = request.ProductId,
                ProductVariantId = p.ProductVariantId,
                Price = Math.Round(p.Price, 2, MidpointRounding.AwayFromZero),
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await ProductGroupPriceReader.ReadAsync(_db, request.ProductId, cancellationToken);
    }
}

internal static class ProductGroupPriceReader
{
    public static async Task<List<ProductGroupPriceDto>> ReadAsync(IApplicationDbContext db, Guid productId, CancellationToken ct)
    {
        var rows = await db.CustomerGroupPrices.AsNoTracking()
            .Where(p => p.ProductId == productId)
            .Join(db.CustomerGroups.AsNoTracking(), p => p.CustomerGroupId, g => g.Id,
                (p, g) => new { p.Id, p.CustomerGroupId, g.Name, g.PricingRuleType, g.DisplayOrder, p.ProductVariantId, p.Price })
            .ToListAsync(ct);

        var variantIds = rows.Where(r => r.ProductVariantId != null).Select(r => r.ProductVariantId!.Value).Distinct().ToList();
        var variantNames = variantIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.ProductVariants.AsNoTracking().Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => string.IsNullOrWhiteSpace(v.Sku) ? v.Id.ToString() : v.Sku!, ct);

        return rows
            .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Name).ThenBy(r => r.ProductVariantId != null)
            .Select(r => new ProductGroupPriceDto
            {
                Id = r.Id,
                CustomerGroupId = r.CustomerGroupId,
                GroupName = r.Name,
                ProductVariantId = r.ProductVariantId,
                VariantName = r.ProductVariantId is Guid v ? variantNames.GetValueOrDefault(v) : null,
                Price = r.Price,
                GroupUsesFixedPrices = r.PricingRuleType == CustomerGroupPricingRuleType.FixedGroupPrice,
            })
            .ToList();
    }
}
