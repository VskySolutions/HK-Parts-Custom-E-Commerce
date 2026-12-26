using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>Returns a page of CMS pages ordered by display order then title, filterable by status,
/// owning group, parent page and a free-text term matched against the title or slug. pageSize 0 returns all
/// (the admin tree view loads every page).</summary>
public record ListCmsPagesQuery(
    CmsContentStatus? Status = null,
    Guid? PageGroupId = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20,
    string? SortBy = null,
    bool SortDescending = false) : IRequest<PaginatedList<CmsPageDto>>;

public class ListCmsPagesQueryHandler : IRequestHandler<ListCmsPagesQuery, PaginatedList<CmsPageDto>>
{
    // Grid column name -> entity property path. Anything else falls back to the natural order below.
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = "Title",
        ["slug"] = "Slug",
        ["status"] = "Status",
        ["template"] = "Template",
        ["displayOrder"] = "DisplayOrder",
        ["createdOnUtc"] = "CreatedOnUtc",
    };

    private readonly IApplicationDbContext _db;

    public ListCmsPagesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsPageDto>> Handle(ListCmsPagesQuery request, CancellationToken cancellationToken)
    {
        IQueryable<CMSPage> query = _db.CMSPages.AsNoTracking().Include(p => p.PageGroup).Include(p => p.Parent);

        if (request.Status is CmsContentStatus status)
            query = query.Where(p => p.Status == status);

        if (request.PageGroupId is Guid groupId)
            query = query.Where(p => p.PageGroupId == groupId);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term));
        }

        var ordered = query.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: q => q.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Title));

        var page = await PaginatedList<CMSPage>.CreateAsync(ordered, request.Page, request.PageSize, cancellationToken);
        var ids = page.Items.Select(p => p.Id).ToList();

        var drafts = await _db.CMSPageDrafts.Where(d => ids.Contains(d.PageId))
            .GroupBy(d => d.PageId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
        var children = await _db.CMSPages.Where(p => p.ParentId != null && ids.Contains(p.ParentId.Value))
            .GroupBy(p => p.ParentId!.Value).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        var now = DateTime.UtcNow;
        var items = page.Items.Select(p =>
        {
            var d = CmsPageDto.From(p, now);
            // The list doesn't need the heavy content.
            d.Body = null; d.Styles = null; d.Scripts = null; d.Embed = null; d.ShortDescription = null;
            d.Tabs = new(); d.Extra = new();
            d.DraftCount = drafts.GetValueOrDefault(p.Id);
            d.ChildCount = children.GetValueOrDefault(p.Id);
            return d;
        }).ToList();
        return new PaginatedList<CmsPageDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}
