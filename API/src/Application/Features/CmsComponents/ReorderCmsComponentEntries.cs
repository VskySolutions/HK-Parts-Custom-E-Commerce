using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Sets entry order within a component; with <c>PageId</c>, their order on that page instead.</summary>
/// <summary>Entry order in the component; with PageId their order on that page; with CategoryId their order in that category.</summary>
public record ReorderCmsComponentEntriesCommand(Guid ComponentId, List<Guid> OrderedIds, Guid? PageId = null, Guid? CategoryId = null) : IRequest;

public class ReorderCmsComponentEntriesCommandHandler : IRequestHandler<ReorderCmsComponentEntriesCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsComponentEntriesCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsComponentEntriesCommand request, CancellationToken ct)
    {
        var ids = request.OrderedIds ?? new List<Guid>();
        if (request.PageId is { } pageId)
        {
            var links = await _db.CMSComponentEntryPages.Where(p => p.PageId == pageId && ids.Contains(p.EntryId)).ToListAsync(ct);
            foreach (var l in links) l.DisplayOrder = ids.IndexOf(l.EntryId);
        }
        else if (request.CategoryId is { } categoryId)
        {
            var links = await _db.CMSComponentEntryComponentCategories.Where(c => c.CategoryId == categoryId && ids.Contains(c.EntryId)).ToListAsync(ct);
            foreach (var l in links) l.SortInCategory = ids.IndexOf(l.EntryId);
        }
        else
        {
            var rows = await _db.CMSComponentEntries.Where(e => e.ComponentId == request.ComponentId && ids.Contains(e.Id)).ToListAsync(ct);
            foreach (var e in rows) e.DisplayOrder = ids.IndexOf(e.Id);
        }
        await _db.SaveChangesAsync(ct);
    }
}

