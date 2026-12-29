using FluentValidation;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

/// <summary>
/// Pages of CTAs. With <c>PageId</c> only CTAs on that page are returned, in their order on that page
/// (PHP "sort by page"); otherwise by global display order.
/// </summary>
public record ListCmsCtasQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? IsActive = null,
    string? Location = null, Guid? PageId = null, string? SortBy = null, bool SortDescending = false) : IRequest<PaginatedList<CmsCtaDto>>;

public class ListCmsCtasQueryHandler : IRequestHandler<ListCmsCtasQuery, PaginatedList<CmsCtaDto>>
{
    // Maps incoming grid column names (case-insensitive) to entity property paths for dynamic sorting.
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["location"] = "Location",
        ["displayOrder"] = "DisplayOrder",
        ["isActive"] = "IsActive",
        ["activeAtUtc"] = "ActiveAtUtc",
        ["expireAtUtc"] = "ExpireAtUtc",
    };

    private readonly IApplicationDbContext _db;
    public ListCmsCtasQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsCtaDto>> Handle(ListCmsCtasQuery request, CancellationToken ct)
    {
        var q = _db.CMSCtas.AsNoTracking().WithDetails();

        // Filter by CTA name or title when a search term is provided.
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(c => c.Name.Contains(term) || (c.Title != null && c.Title.Contains(term)));
        }

        // Filter by active status when specified.
        if (request.IsActive.HasValue) q = q.Where(c => c.IsActive == request.IsActive.Value);

        // Filter by placement location when specified.
        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            var loc = request.Location.Trim();
            q = q.Where(c => c.Location == loc);
        }

        // Restrict to CTAs assigned to the selected page when PageId is provided.
        IQueryable<CMSCta> ordered;
        if (request.PageId is { } pageId)
        {
            q = q.Where(c => c.Pages.Any(p => p.PageId == pageId));
            ordered = q.ApplySort(
                request.SortBy,
                request.SortDescending,
                SortMap,
                defaultSort: x => x
                    .OrderBy(c => c.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault())
                    .ThenBy(c => c.Name));
        }
        else
        {
            ordered = q.ApplySort(
                request.SortBy,
                request.SortDescending,
                SortMap,
                defaultSort: x => x.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name));
        }


        //IOrderedQueryable<CMSCta> ordered;
        //if (request.PageId is { } pageId)
        //{
        //    ordered = q.Where(c => c.Pages.Any(p => p.PageId == pageId))
        //        .OrderBy(c => c.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault())
        //        .ThenBy(c => c.Name);
        //}
        //else
        //{
        //    ordered = q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name);
        //}


        //IOrderedQueryable<CMSCta> ordered;
        //if (request.PageId is { } pageId)
        //{
        //    ordered = q.Where(c => c.Pages.Any(p => p.PageId == pageId))
        //        .OrderBy(c => c.Pages.Where(p => p.PageId == pageId).Select(p => p.DisplayOrder).FirstOrDefault())
        //        .ThenBy(c => c.Name);
        //}
        //else
        //{
        //    ordered = q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name);
        //}

        var page = await PaginatedList<CMSCta>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<CmsCtaDto>(page.Items.Select(CmsCtaDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

