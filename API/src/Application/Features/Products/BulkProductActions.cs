using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Products;

/// <summary>Result of a product-list bulk action: how many products it changed.</summary>
public class BulkProductResultDto
{
    public int Affected { get; set; }
}

/// <summary>Product list bulk action: mark the ticked products Active (published) or Inactive (draft).</summary>
public record SetProductsPublishedCommand(IReadOnlyList<Guid> ProductIds, bool IsPublished) : IRequest<BulkProductResultDto>;

public class SetProductsPublishedValidator : AbstractValidator<SetProductsPublishedCommand>
{
    public SetProductsPublishedValidator()
    {
        RuleFor(x => x.ProductIds).NotEmpty().WithMessage("Select at least one product.")
            .Must(ids => ids.Count <= BulkProductLimits.MaxIds).WithMessage($"Select at most {BulkProductLimits.MaxIds} products.");
    }
}

public class SetProductsPublishedHandler : IRequestHandler<SetProductsPublishedCommand, BulkProductResultDto>
{
    private readonly IApplicationDbContext _db;

    public SetProductsPublishedHandler(IApplicationDbContext db) => _db = db;

    public async Task<BulkProductResultDto> Handle(SetProductsPublishedCommand request, CancellationToken ct)
    {
        var ids = request.ProductIds.Distinct().ToList();
        // Loaded (not ExecuteUpdate) so the audit fields are stamped like a normal save.
        var products = await _db.Products.Where(p => ids.Contains(p.Id) && p.IsPublished != request.IsPublished).ToListAsync(ct);
        foreach (var p in products)
            p.IsPublished = request.IsPublished;

        await _db.SaveChangesAsync(ct);
        return new BulkProductResultDto { Affected = products.Count };
    }
}

/// <summary>Product list bulk action: soft-delete the ticked products (same as deleting each one).</summary>
public record DeleteProductsCommand(IReadOnlyList<Guid> ProductIds) : IRequest<BulkProductResultDto>;

public class DeleteProductsValidator : AbstractValidator<DeleteProductsCommand>
{
    public DeleteProductsValidator()
    {
        RuleFor(x => x.ProductIds).NotEmpty().WithMessage("Select at least one product.")
            .Must(ids => ids.Count <= BulkProductLimits.MaxIds).WithMessage($"Select at most {BulkProductLimits.MaxIds} products.");
    }
}

public class DeleteProductsHandler : IRequestHandler<DeleteProductsCommand, BulkProductResultDto>
{
    private readonly IApplicationDbContext _db;

    public DeleteProductsHandler(IApplicationDbContext db) => _db = db;

    public async Task<BulkProductResultDto> Handle(DeleteProductsCommand request, CancellationToken ct)
    {
        var ids = request.ProductIds.Distinct().ToList();
        var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        _db.Products.RemoveRange(products);

        await _db.SaveChangesAsync(ct);
        return new BulkProductResultDto { Affected = products.Count };
    }
}

internal static class BulkProductLimits
{
    // The list shows at most 100 rows per page; this leaves room without unbounded IN lists.
    public const int MaxIds = 500;
}
