using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Promotions;

/// <summary>PHP coupon list: coupon-gated discounts, ordered by name, searched by name or code.</summary>
public record ListPromotionsQuery(
    int Page = 1, int PageSize = 25, string? Search = null, bool? IsActive = null,
    string? SortBy = null, bool SortDescending = false) : IRequest<PaginatedList<PromotionListItemDto>>;

public class ListPromotionsHandler : IRequestHandler<ListPromotionsQuery, PaginatedList<PromotionListItemDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["isActive"] = "IsActive",
        ["startDateUtc"] = "StartDateUtc",
        ["endDateUtc"] = "EndDateUtc",
        ["discountAmount"] = "Value",
        ["createdOnUtc"] = "CreatedOnUtc",
    };

    private readonly IApplicationDbContext _db;

    public ListPromotionsHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<PromotionListItemDto>> Handle(ListPromotionsQuery request, CancellationToken ct)
    {
        var query = _db.Discounts.AsNoTracking().Where(d => d.RequiresCoupon);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(d => d.Name.Contains(term) || d.CouponCodes.Any(c => c.Code.Contains(term)));
        }
        if (request.IsActive.HasValue)
            query = query.Where(d => d.IsActive == request.IsActive.Value);

        var ordered = query.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: q => q.OrderBy(d => d.Name));
        var page = await PaginatedList<Discount>.CreateAsync(ordered, request.Page, request.PageSize, ct);

        var ids = page.Items.Select(d => d.Id).ToList();
        var codes = (await _db.CouponCodes.AsNoTracking().Where(c => ids.Contains(c.DiscountId)).ToListAsync(ct))
            .GroupBy(c => c.DiscountId)
            .ToDictionary(g => g.Key, g => PromotionWriter.PrimaryCode(g)!);

        var items = page.Items.Select(d =>
        {
            codes.TryGetValue(d.Id, out var code);
            return new PromotionListItemDto
            {
                Id = d.Id,
                Name = d.Name,
                IsActive = d.IsActive,
                CouponCode = code?.Code,
                StartDateUtc = d.StartDateUtc ?? code?.StartDateUtc,
                EndDateUtc = d.EndDateUtc ?? code?.EndDateUtc,
                DiscountType = d.Type,
                DiscountAmount = d.Value,
                TotalUses = code?.RedemptionCount ?? 0,
                UsesPerCoupon = code?.MaxRedemptions,
            };
        }).ToList();

        return new PaginatedList<PromotionListItemDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}

public record GetPromotionQuery(Guid Id) : IRequest<PromotionDto>;

public class GetPromotionHandler : IRequestHandler<GetPromotionQuery, PromotionDto>
{
    private readonly IApplicationDbContext _db;

    public GetPromotionHandler(IApplicationDbContext db) => _db = db;

    public async Task<PromotionDto> Handle(GetPromotionQuery request, CancellationToken ct)
    {
        var discount = await _db.Discounts.AsNoTracking()
            .Include(d => d.CouponCodes)
            .Include(d => d.CustomerGroups)
            .Include(d => d.Categories)
            .Include(d => d.Manufacturers)
            .Include(d => d.Products)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.Id == request.Id && d.RequiresCoupon, ct)
            ?? throw new NotFoundException("Promotion", request.Id);

        var productIds = discount.Products.Select(p => p.ProductId).ToList();
        var products = productIds.Count == 0
            ? new List<PromotionProductDto>()
            : await _db.Products.AsNoTracking().IgnoreQueryFilters()
                .Where(p => productIds.Contains(p.Id))
                .OrderBy(p => p.Name)
                .Select(p => new PromotionProductDto { Id = p.Id, Sku = p.Sku, Name = p.Name })
                .ToListAsync(ct);

        return PromotionDto.From(discount, PromotionWriter.PrimaryCode(discount.CouponCodes), products);
    }
}

/// <summary>Brands for the "Allowed For Selected Brands" list, by name.</summary>
public record ListPromotionBrandsQuery() : IRequest<List<PromotionBrandOptionDto>>;

public class ListPromotionBrandsHandler : IRequestHandler<ListPromotionBrandsQuery, List<PromotionBrandOptionDto>>
{
    private readonly IApplicationDbContext _db;

    public ListPromotionBrandsHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PromotionBrandOptionDto>> Handle(ListPromotionBrandsQuery request, CancellationToken ct) =>
        await _db.Manufacturers.AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new PromotionBrandOptionDto(m.Id, m.Name))
            .ToListAsync(ct);
}
