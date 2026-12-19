using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Soft-deletes a category and unlinks it from its entries (an entry keeps its other categories).</summary>
public record DeleteCmsComponentCategoryCommand(Guid Id) : IRequest;

public class DeleteCmsComponentCategoryCommandHandler : IRequestHandler<DeleteCmsComponentCategoryCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsComponentCategoryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsComponentCategoryCommand request, CancellationToken ct)
    {
        var e = await _db.CMSComponentCategories.FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (e is null) return;
        var links = await _db.CMSComponentEntryComponentCategories.Where(x => x.CategoryId == e.Id).ToListAsync(ct);
        _db.CMSComponentEntryComponentCategories.RemoveRange(links);
        // Its relations (Associations → Category relations), and other categories' links to it.
        var relations = await _db.CMSComponentCategoryRelations
            .Where(x => x.CategoryId == e.Id || (x.Kind == CMSComponentCategoryRelation.KindCategory && x.TargetId == e.Id)).ToListAsync(ct);
        _db.CMSComponentCategoryRelations.RemoveRange(relations);
        var entries = await _db.CMSComponentEntries.Include(x => x.ComponentCategories).ThenInclude(c => c.Category)
            .Where(x => x.CategoryId == e.Id || x.ComponentCategories.Any(c => c.CategoryId == e.Id)).ToListAsync(ct);
        foreach (var en in entries)
            en.CategoryId = en.ComponentCategories.Where(c => c.CategoryId != e.Id && c.Category != null)
                .OrderBy(c => c.SortInEntry).ThenBy(c => c.Category!.DisplayOrder).Select(c => (Guid?)c.CategoryId).FirstOrDefault();
        _db.CMSComponentCategories.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

