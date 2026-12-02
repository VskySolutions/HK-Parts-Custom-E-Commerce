using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

/// <summary>Sets the global widget order, or with <c>PageId</c> the order of widgets on that page.</summary>
public record ReorderCmsWidgetsCommand(List<Guid> OrderedIds, Guid? PageId = null) : IRequest;

public class ReorderCmsWidgetsCommandHandler : IRequestHandler<ReorderCmsWidgetsCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsWidgetsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsWidgetsCommand request, CancellationToken ct)
    {
        var ids = request.OrderedIds ?? new List<Guid>();
        if (request.PageId is { } pageId)
        {
            var links = await _db.CMSWidgetPages.Where(p => p.PageId == pageId && ids.Contains(p.WidgetId)).ToListAsync(ct);
            foreach (var l in links) l.DisplayOrder = ids.IndexOf(l.WidgetId);
        }
        else
        {
            var rows = await _db.CMSWidgets.Where(w => ids.Contains(w.Id)).ToListAsync(ct);
            foreach (var w in rows) w.DisplayOrder = ids.IndexOf(w.Id);
        }
        await _db.SaveChangesAsync(ct);
    }
}

