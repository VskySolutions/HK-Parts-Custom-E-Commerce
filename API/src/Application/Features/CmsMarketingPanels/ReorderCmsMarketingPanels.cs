using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

/// <summary>Each listed panel's DisplayOrder becomes its index in the list.</summary>
public record ReorderCmsMarketingPanelsCommand(List<Guid> OrderedIds) : IRequest;

public class ReorderCmsMarketingPanelsCommandHandler : IRequestHandler<ReorderCmsMarketingPanelsCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsMarketingPanelsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsMarketingPanelsCommand request, CancellationToken ct)
    {
        var ids = request.OrderedIds ?? new List<Guid>();
        var panels = await _db.CMSMarketingPanels.Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        foreach (var p in panels) p.DisplayOrder = ids.IndexOf(p.Id);
        await _db.SaveChangesAsync(ct);
    }
}

