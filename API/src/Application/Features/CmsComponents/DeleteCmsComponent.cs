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

        var entries = await _db.CMSComponentEntries.Where(x => x.ComponentId == e.Id).ToListAsync(ct);
        var categories = await _db.CMSComponentCategories.Where(x => x.ComponentId == e.Id).ToListAsync(ct);
        _db.CMSComponentEntries.RemoveRange(entries);
        _db.CMSComponentCategories.RemoveRange(categories);
        _db.CMSComponents.Remove(e);

        var widgets = await _db.CMSWidgets.Where(w => w.ComponentId == e.Id).ToListAsync(ct);
        foreach (var w in widgets) w.ComponentId = null;

        await _db.SaveChangesAsync(ct);
    }
}

