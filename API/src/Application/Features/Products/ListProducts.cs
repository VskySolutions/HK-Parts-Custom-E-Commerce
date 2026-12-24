using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Products;

/// <summary>Returns a page of products ordered by display order then name, with optional filters.</summary>
public record ListProductsQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    ProductType? Type = null,
    bool? IsPublished = null,
    Guid? CategoryId = null,
    Guid? ManufacturerId = null,
    bool? IsFeatured = null,

    //New Added
    decimal? MinPrice = null,          
    decimal? MaxPrice = null,          
    string? StockStatus = null,


    string? SortBy = null,
    bool SortDescending = false,
    // Restrict to these ids (resolving the rows behind already-picked related / sub products).
    List<Guid>? Ids = null,
    // Leave this product out (a product picker never offers the product being edited).
    Guid? ExcludeId = null) : IRequest<PaginatedList<ProductListItemDto>>;

public class ListProductsQueryHandler : IRequestHandler<ListProductsQuery, PaginatedList<ProductListItemDto>>
{
    // Grid column name -> entity property path. Anything else falls back to CreatedOnUtc desc.
    // (StockQuantity is a [NotMapped] rollup over InventoryLevels, so it isn't sortable server-side.)
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["sku"] = "Sku",
        ["productType"] = "ProductType",
        ["type"] = "ProductType",          // Inventory grid "Type" column
        ["price"] = "Price",
        ["isPublished"] = "IsPublished",
        ["isFeatured"] = "IsFeatured",
        // Catalog Config "Default Listing Sort" options.
        ["created"] = "CreatedOnUtc",
        ["updated"] = "UpdatedOnUtc",
    };

    private readonly IApplicationDbContext _db;

    public ListProductsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<ProductListItemDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        // Include per-store inventory so the list DTO can roll up on-hand stock (the StockQuantity column
        // was dropped; stock now lives in InventoryLevels). SplitQuery avoids a cartesian blow-up.
        IQueryable<Product> query = _db.Products.AsNoTracking()
            .Include(p => p.InventoryLevels)
            .Include(p => p.Pictures).ThenInclude(pic => pic.Media)
            .AsSplitQuery();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(p => p.Name.Contains(term)
                || (p.Sku != null && p.Sku.Contains(term))
                || (p.Gtin != null && p.Gtin == term));
        }

        if (request.Ids is { Count: > 0 })
            query = query.Where(p => request.Ids.Contains(p.Id));

        if (request.ExcludeId.HasValue)
            query = query.Where(p => p.Id != request.ExcludeId.Value);

        if (request.Type.HasValue)
            query = query.Where(p => p.ProductType == request.Type.Value);

        if (request.IsPublished.HasValue)
            query = query.Where(p => p.IsPublished == request.IsPublished.Value);

        if (request.IsFeatured.HasValue)
            query = query.Where(p => p.IsFeatured == request.IsFeatured.Value);

        if (request.ManufacturerId.HasValue)
            query = query.Where(p => p.ManufacturerId == request.ManufacturerId.Value);

        if (request.CategoryId.HasValue)
            query = query.Where(p => p.ProductCategories.Any(c => c.CategoryId == request.CategoryId.Value));

        //Added For New Advanced Filters

        if (request.MinPrice.HasValue)
            query = query.Where(p => p.Price >= request.MinPrice.Value);

        if (request.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= request.MaxPrice.Value);

        if (!string.IsNullOrWhiteSpace(request.StockStatus))
        {
            var status = request.StockStatus.Trim().ToLowerInvariant();
            if (status == "in_stock")
                query = query.Where(p => p.InventoryLevels.Sum(i => i.StockQuantity - i.ReservedQuantity) > 0);
            else if (status == "out_of_stock")
                query = query.Where(p => p.InventoryLevels.Sum(i => i.StockQuantity - i.ReservedQuantity) <= 0);
            else if (status == "low_stock")
                query = query.Where(p => p.InventoryLevels.Sum(i => i.StockQuantity) > 0
                                     && p.InventoryLevels.Sum(i => i.StockQuantity) <= 5);
            //query = query.Where(p => p.InventoryLevels.Sum(i => i.StockQuantity - i.ReservedQuantity) > 0
            //                          && p.InventoryLevels.Sum(i => i.StockQuantity - i.ReservedQuantity) <= 5);
        }

        var ordered = query.ApplySort(request.SortBy, request.SortDescending, SortMap);

        var page = await PaginatedList<Product>.CreateAsync(ordered, request.Page, request.PageSize, cancellationToken);
        var items = page.Items.Select(ProductListItemDto.From).ToList();

        // List counters in one aggregate query for just this page (no extra Includes on the main query).
        var ids = items.Select(i => i.Id).ToList();
        var counts = await _db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                Images = p.Pictures.Count(pic => pic.ProductVariantId == null && pic.Media!.MediaType == MediaType.Image),
                Variants = p.Variants.Count(v => !v.Deleted),
                Members = p.GroupedMembers.Count(),
                Options = p.AttributeMappings.Count(),
                Attachments = p.Attachments.Count(),
            })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        foreach (var item in items)
        {
            if (!counts.TryGetValue(item.Id, out var c)) continue;
            item.ImageCount = c.Images;
            item.SubProductCount = item.ProductType == ProductType.Grouped ? c.Members : c.Variants;
            item.OptionCount = c.Options;
            item.AttachmentCount = c.Attachments;
        }

        return new PaginatedList<ProductListItemDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}
