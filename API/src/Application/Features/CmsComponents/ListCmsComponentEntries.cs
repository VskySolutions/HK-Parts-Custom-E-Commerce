using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record ListCmsComponentEntriesQuery(
    Guid ComponentId,
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    Guid? CategoryId = null,
    bool? IsActive = null,
    bool? IsFeatured = null,
    Guid? PageId = null,
    Guid? ParentEntryId = null,
    // With CategoryId: list in that category's own entry order (Category Sort → Sort entries).
    bool CategoryOrder = false) : IRequest<PaginatedList<CmsComponentEntryDto>>;

public class ListCmsComponentEntriesQueryHandler : IRequestHandler<ListCmsComponentEntriesQuery, PaginatedList<CmsComponentEntryDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsComponentEntriesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsComponentEntryDto>> Handle(ListCmsComponentEntriesQuery request, CancellationToken ct)
    {
        var q = _db.CMSComponentEntries.AsNoTracking().WithDetails().Where(e => e.ComponentId == request.ComponentId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(e => e.Name.Contains(term) || (e.Subtitle != null && e.Subtitle.Contains(term)) || (e.Tags != null && e.Tags.Contains(term)) || (e.Alias != null && e.Alias.Contains(term)));
        }
        if (request.CategoryId.HasValue) q = q.Where(e => e.ComponentCategories.Any(c => c.CategoryId == request.CategoryId));
        if (request.IsActive.HasValue) q = q.Where(e => e.IsActive == request.IsActive.Value);
        if (request.IsFeatured.HasValue) q = q.Where(e => e.IsFeatured == request.IsFeatured.Value);
        if (request.PageId.HasValue) q = q.Where(e => e.Pages.Any(p => p.PageId == request.PageId));
        // Sub-component entries are listed per parent entry (PHP listing_entry/{alias}/{parent}).
        if (request.ParentEntryId.HasValue) q = q.Where(e => e.ParentEntryId == request.ParentEntryId);

        // Filtered to a page: that page's own order (Widgets → Sort items; what the storefront shows), else the list order.
        // Filtered to a category (Manage Components → Category Sort, "Sort entries" per category): that category's order.
        var ordered = request.PageId is { } pid
            ? q.OrderBy(e => e.Pages.Where(p => p.PageId == pid).Select(p => p.DisplayOrder).FirstOrDefault()).ThenBy(e => e.Name)
            : request.CategoryId is { } cid && request.CategoryOrder
                ? q.OrderBy(e => e.ComponentCategories.Where(c => c.CategoryId == cid).Select(c => c.SortInCategory).FirstOrDefault()).ThenBy(e => e.DisplayOrder)
                : q.OrderBy(e => e.DisplayOrder).ThenBy(e => e.Name);
        var page = await PaginatedList<CMSComponentEntry>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        var items = page.Items.Select(CmsComponentEntryDto.From).ToList();
        await CommentCounts.FillAsync(_db, items, ct);
        await ComponentQuery.FillUploadsAsync(_db, items, ct);
        return new PaginatedList<CmsComponentEntryDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}

