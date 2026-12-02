using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

/// <summary>
/// Reorders CTAs. With <c>PageId</c> it sets the order on that page only (PHP sort-by-page); without it,
/// the global display order.
/// </summary>
public record ReorderCmsCtasCommand(List<Guid> OrderedIds, Guid? PageId = null) : IRequest;

public class ReorderCmsCtasCommandHandler : IRequestHandler<ReorderCmsCtasCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsCtasCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsCtasCommand request, CancellationToken ct)
    {
        var ids = request.OrderedIds ?? new List<Guid>();
        if (request.PageId is { } pageId)
        {
            var links = await _db.CMSCtaPages.Where(p => p.PageId == pageId && ids.Contains(p.CtaId)).ToListAsync(ct);
            foreach (var l in links) l.DisplayOrder = ids.IndexOf(l.CtaId);
        }
        else
        {
            var ctas = await _db.CMSCtas.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
            foreach (var c in ctas) c.DisplayOrder = ids.IndexOf(c.Id);
        }
        await _db.SaveChangesAsync(ct);
    }
}

