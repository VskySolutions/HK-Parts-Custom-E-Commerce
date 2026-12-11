using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.StorefrontCatalog;

/// <summary>
/// Shared query composition for the public storefront catalog: the published-only restriction,
/// primary-image eager-loading, and the listing sort used by the category/tag/manufacturer pages.
/// Soft-deleted rows are already excluded by the entities' global query filters.
/// </summary>
public static class StorefrontQueries
{
    /// <summary>The specification attribute shown as the New / Used badge (PHP custom attribute "condition").</summary>
    public const string ConditionAttribute = "Condition";

    /// <summary>The product's condition, or null when not set or its specification values were not loaded.</summary>
    public static string? ConditionName(this Product product) =>
        product.SpecificationValues
            .Select(v => v.SpecificationAttributeOption)
            .FirstOrDefault(o => o?.SpecificationAttribute?.Name == ConditionAttribute)?.Value;

    /// <summary>Eager-loads only the condition out of the product's specification values.</summary>
    public static IQueryable<Product> WithCondition(this IQueryable<Product> query) =>
        query.Include(p => p.SpecificationValues.Where(v => v.SpecificationAttributeOption!.SpecificationAttribute!.Name == ConditionAttribute))
            .ThenInclude(v => v.SpecificationAttributeOption).ThenInclude(o => o!.SpecificationAttribute);

    /// <summary>Restricts to published products (soft-deleted rows are already filtered out globally).</summary>
    public static IQueryable<Product> Published(this IQueryable<Product> query) =>
        query.Where(p => p.IsPublished);

    /// <summary>Eager-loads what a summary card needs: the product-level media (primary image), the stock levels and the condition.</summary>
    public static IQueryable<Product> WithSummaryData(this IQueryable<Product> query) =>
        query.AsSplitQuery().WithCondition().Include(p => p.InventoryLevels).Include(p => p.Pictures.Where(i => i.ProductVariantId == null)).ThenInclude(pic => pic.Media);

    /// <summary>
    /// Applies the storefront listing sort. Supported keys: <c>price</c>/<c>price_desc</c>,
    /// <c>name</c>/<c>name_desc</c>, <c>newest</c>/<c>oldest</c>. An empty or unrecognised value
    /// falls back to the curated order (display order, then name).
    /// </summary>
    public static IQueryable<Product> ApplyStorefrontSort(this IQueryable<Product> query, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "price" or "price_asc" => query.OrderBy(p => p.Price == null).ThenBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "name" or "name_asc" => query.OrderBy(p => p.Name),
            "name_desc" => query.OrderByDescending(p => p.Name),
            "newest" => query.OrderByDescending(p => p.CreatedOnUtc).ThenBy(p => p.Name),
            "oldest" => query.OrderBy(p => p.CreatedOnUtc).ThenBy(p => p.Name),
            _ => query.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name),
        };
}
