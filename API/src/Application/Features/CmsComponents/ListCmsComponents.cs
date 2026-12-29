using FluentValidation;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.ProductCustomFields;
using HKPartsEcommerce.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Threading;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>All components (definitions) in menu order, with entry/category counts.</summary>
public record ListCmsComponentsQuery(bool ActiveOnly = false, int Page = 1, int PageSize = 20, string? Search = null, string? SortBy = null, bool SortDescending = false) : IRequest<PaginatedList<CmsComponentDto>>;

public class ListCmsComponentsQueryHandler : IRequestHandler<ListCmsComponentsQuery, PaginatedList<CmsComponentDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["alis"] = "Alis",
    };

    private readonly IApplicationDbContext _db;
    public ListCmsComponentsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsComponentDto>> Handle(ListCmsComponentsQuery request, CancellationToken ct)
    {
        //var q = _db.CMSComponents.AsNoTracking();
        //if (request.ActiveOnly) q = q.Where(c => c.IsActive);
        //var rows = await q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
        //    .Select(c => new { C = c, Entries = c.Entries.Count(), Categories = c.Categories.Count(), ParentName = c.Parent != null ? c.Parent.Name : null })
        //    .ToListAsync(ct);
        //return rows.Select(r => { var d = CmsComponentDto.From(r.C, r.Entries, r.Categories); d.ParentName = r.ParentName; return d; }).ToList();

        IQueryable<CMSComponent> query = _db.CMSComponents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(f => f.Name.Contains(term) || f.Alias.Contains(term));
        }

        var ordered = query.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: q => q.OrderBy(m => m.DisplayOrder).ThenBy(m => m.Name));

        var page = await PaginatedList<CMSComponent>.CreateAsync(ordered, request.Page, request.PageSize, ct);

        var ids = page.Items.Select(c => c.Id).ToList();

        var details = await _db.CMSComponents
            .AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new
            {
                c.Id,
                Entries = c.Entries.Count(),
                Categories = c.Categories.Count(),
                ParentName = c.Parent != null ? c.Parent.Name : null
            })
            .ToDictionaryAsync(c => c.Id, ct);

        var items = page.Items.Select(c =>
        {
            var detail = details[c.Id];
            var dto = CmsComponentDto.From(c, detail.Entries, detail.Categories);
            dto.ParentName = detail.ParentName;
            return dto;
        }).ToList();

        return new PaginatedList<CmsComponentDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }

}

