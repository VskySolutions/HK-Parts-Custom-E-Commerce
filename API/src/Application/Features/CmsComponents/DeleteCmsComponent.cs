using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Soft-deletes a component with its categories and entries. Widgets that used it lose their source.</summary>
public record DeleteCmsComponentCommand(Guid Id) : IRequest;

public class DeleteCmsComponentCommandHandler : IRequestHandler<DeleteCmsComponentCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsComponentCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsComponentCommand request, CancellationToken ct)
    {
        var e = await _db.CMSComponents.FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (e is null) return;

        // PHP deleted the sub-components with their parent; do the same (one level deep is all PHP built).
        var ids = await _db.CMSComponents.Where(c => c.Id == e.Id || c.ParentId == e.Id).Select(c => c.Id).ToListAsync(ct);
        var components = await _db.CMSComponents.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        var entries = await _db.CMSComponentEntries.Where(x => ids.Contains(x.ComponentId)).ToListAsync(ct);
        var categories = await _db.CMSComponentCategories.Where(x => ids.Contains(x.ComponentId)).ToListAsync(ct);
        _db.CMSComponentEntries.RemoveRange(entries);
        _db.CMSComponentCategories.RemoveRange(categories);
        _db.CMSComponents.RemoveRange(components);

        var widgets = await _db.CMSWidgets.Where(w => w.ComponentId != null && ids.Contains(w.ComponentId.Value)).ToListAsync(ct);
        foreach (var w in widgets) w.ComponentId = null;

        await _db.SaveChangesAsync(ct);
    }
}

