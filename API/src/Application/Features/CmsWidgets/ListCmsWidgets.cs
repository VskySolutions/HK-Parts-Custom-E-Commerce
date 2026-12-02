using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

/// <summary>Widgets in display order; with <c>PageId</c> only those placed on that page (in page order).</summary>
public record ListCmsWidgetsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? IsActive = null,
    Guid? PageId = null, Guid? ComponentId = null) : IRequest<PaginatedList<CmsWidgetDto>>;

public class ListCmsWidgetsQueryHandler : IRequestHandler<ListCmsWidgetsQuery, PaginatedList<CmsWidgetDto>>
{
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

        IOrderedQueryable<CMSWidget> ordered;
        if (request.PageId is { } pageId)
        {
            ordered = q.Where(w => w.Pages.Any(p => p.PageId == pageId))
                .OrderBy(w => w.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault())
                .ThenBy(w => w.Name);
        }
        else
        {
            ordered = q.OrderBy(w => w.DisplayOrder).ThenBy(w => w.Name);
        }

        var page = await PaginatedList<CMSWidget>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<CmsWidgetDto>(page.Items.Select(CmsWidgetDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

