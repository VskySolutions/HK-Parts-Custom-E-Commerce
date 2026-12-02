using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

public record ListCmsMarketingPanelsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? IsActive = null,
    string? SortBy = null, bool SortDescending = false) : IRequest<PaginatedList<CmsMarketingPanelDto>>;

public class ListCmsMarketingPanelsQueryHandler : IRequestHandler<ListCmsMarketingPanelsQuery, PaginatedList<CmsMarketingPanelDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name", ["displayOrder"] = "DisplayOrder", ["isActive"] = "IsActive",
        ["activeAtUtc"] = "ActiveAtUtc", ["expireAtUtc"] = "ExpireAtUtc",
    };

    private readonly IApplicationDbContext _db;
    public ListCmsMarketingPanelsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsMarketingPanelDto>> Handle(ListCmsMarketingPanelsQuery request, CancellationToken ct)
    {
        var q = _db.CMSMarketingPanels.AsNoTracking().WithMedia();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(p => p.Name.Contains(term) || (p.Caption != null && p.Caption.Contains(term)));
        }
        if (request.IsActive.HasValue) q = q.Where(p => p.IsActive == request.IsActive.Value);

        var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: x => x.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name));
        var page = await PaginatedList<CMSMarketingPanel>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<CmsMarketingPanelDto>(page.Items.Select(CmsMarketingPanelDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

