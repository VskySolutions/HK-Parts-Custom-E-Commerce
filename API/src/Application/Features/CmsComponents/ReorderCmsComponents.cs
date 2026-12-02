using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record ReorderCmsComponentsCommand(List<Guid> OrderedIds) : IRequest;

public class ReorderCmsComponentsCommandHandler : IRequestHandler<ReorderCmsComponentsCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsComponentsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsComponentsCommand request, CancellationToken ct)
    {
        var ids = request.OrderedIds ?? new List<Guid>();
        var rows = await _db.CMSComponents.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        foreach (var c in rows) c.DisplayOrder = ids.IndexOf(c.Id);
        await _db.SaveChangesAsync(ct);
    }
}

