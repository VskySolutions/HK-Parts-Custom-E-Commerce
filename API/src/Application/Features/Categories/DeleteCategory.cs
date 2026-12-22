using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HKPartsEcommerce.Application.Features.Categories;

/// <summary>Soft-deletes a category (idempotent).</summary>
public record DeleteCategoryCommand(Guid Id) : IRequest;

public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteCategoryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (entity is null)
            return;

        var associatedProducts = await (
            from pc in _db.ProductCategories
            join p in _db.Products on pc.ProductId equals p.Id
            where pc.CategoryId == request.Id && !p.Deleted
            select p.Name).Distinct().ToListAsync(cancellationToken);

        if (associatedProducts.Any())
        {
            var productNames = string.Join("\n", associatedProducts);

            throw new ConflictException(
                $"Cannot delete this category because it is associated with the following products:\n{productNames}"
            );
        }

        _db.Categories.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
