using FluentValidation;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using HKPartsEcommerce.Application.Common.Extensions;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

/// <summary>Widgets in display order; with <c>PageId</c> only those placed on that page (in page order).</summary>
public record ListCmsWidgetsQuery(int Page = 1, int PageSize = 20, string? Search = null, string? SortBy = null, bool SortDescending = false, bool? IsActive = null,
    Guid? PageId = null, Guid? ComponentId = null) : IRequest<PaginatedList<CmsWidgetDto>>;

public class ListCmsWidgetsQueryHandler : IRequestHandler<ListCmsWidgetsQuery, PaginatedList<CmsWidgetDto>>
{

    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["template"] = "Template",
        ["isActive"] = "IsActive",
        ["displayOrder"] = "DisplayOrder"
    };

    private readonly IApplicationDbContext _db;
    public ListCmsWidgetsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsWidgetDto>> Handle(ListCmsWidgetsQuery request, CancellationToken ct)
    {
        var q = _db.CMSWidgets.AsNoTracking().WithDetails();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(w => w.Name.Contains(term) || (w.Title != null && w.Title.Contains(term)));
        }
        if (request.IsActive.HasValue) q = q.Where(w => w.IsActive == request.IsActive.Value);
        if (request.ComponentId.HasValue) q = q.Where(w => w.ComponentId == request.ComponentId);

        //IOrderedQueryable<CMSWidget> ordered;

        //if (request.PageId is { } pageId)
        //{
        //    q = q.Where(w => w.Pages.Any(p => p.PageId == pageId))
        //        .OrderBy(w => w.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault())
        //        .ThenBy(w => w.Name);
        //}

        //var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
        //    defaultSort: q => q.OrderBy(m => m.DisplayOrder).ThenBy(m => m.Name));

        IQueryable<CMSWidget> source = q;

        if (request.PageId.HasValue)
        {
            var pageId = request.PageId.Value;
            source = source.Where(w => w.Pages.Any(p => p.PageId == pageId));
        }

        IQueryable<CMSWidget> ordered;

        if (string.Equals(request.SortBy, "pages", StringComparison.OrdinalIgnoreCase))
        {
            ordered = request.SortDescending ? source.OrderByDescending(w => w.Pages.Count).ThenBy(w => w.Name) : source.OrderBy(w => w.Pages.Count).ThenBy(w => w.Name);
        }
        else if (string.Equals(request.SortBy, "componentName", StringComparison.OrdinalIgnoreCase))
        {
            ordered = request.SortDescending ? source.OrderByDescending(w => w.Component != null ? w.Component.Name : null) : source.OrderBy(w => w.Component != null ? w.Component.Name : null);
        }
        else if (request.PageId.HasValue)
        {
            var pageId = request.PageId.Value;
            ordered = source.ApplySort(request.SortBy, request.SortDescending, SortMap,
                defaultSort: q => q.OrderBy(w => w.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault()).ThenBy(w => w.Name)
            );
        }
        else
        {
            ordered = source.ApplySort(request.SortBy, request.SortDescending, SortMap,
                defaultSort: q => q.OrderBy(w => w.DisplayOrder).ThenBy(w => w.Name)
            );
        }

        var page = await PaginatedList<CMSWidget>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<CmsWidgetDto>(page.Items.Select(CmsWidgetDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

