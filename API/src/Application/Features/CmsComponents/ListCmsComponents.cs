using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>All components (definitions) in menu order, with entry/category counts.</summary>
public record ListCmsComponentsQuery(bool ActiveOnly = false) : IRequest<IReadOnlyList<CmsComponentDto>>;

public class ListCmsComponentsQueryHandler : IRequestHandler<ListCmsComponentsQuery, IReadOnlyList<CmsComponentDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsComponentsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsComponentDto>> Handle(ListCmsComponentsQuery request, CancellationToken ct)
    {
        var q = _db.CMSComponents.AsNoTracking();
        if (request.ActiveOnly) q = q.Where(c => c.IsActive);
        var rows = await q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new { C = c, Entries = c.Entries.Count(), Categories = c.Categories.Count(), ParentName = c.Parent != null ? c.Parent.Name : null })
            .ToListAsync(ct);
        return rows.Select(r => { var d = CmsComponentDto.From(r.C, r.Entries, r.Categories); d.ParentName = r.ParentName; return d; }).ToList();
    }
}

