using FluentValidation;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record ListOverlayCampaignsQuery(int Page = 1, int PageSize = 20, string? Search = null, string? SortBy = null, bool SortDescending = false, bool? IsActive = null,
    string? Type = null) : IRequest<PaginatedList<OverlayCampaignDto>>;

public class ListOverlayCampaignsQueryHandler : IRequestHandler<ListOverlayCampaignsQuery, PaginatedList<OverlayCampaignDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name",
        ["type"] = "Type",
        ["targeting"] = "Targeting",
        ["window"] = "ActiveAtUtc",
        ["isActive"] = "IsActive",
        ["stats"] = "Views"
    };

    private readonly IApplicationDbContext _db;
    public ListOverlayCampaignsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<OverlayCampaignDto>> Handle(ListOverlayCampaignsQuery request, CancellationToken ct)
    {
        var q = _db.OverlayCampaigns.AsNoTracking().WithDetails();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(c => c.Name.Contains(term));
        }
        if (request.IsActive.HasValue) q = q.Where(c => c.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Type)) q = q.Where(c => c.Type == request.Type);

        //var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
        //    defaultSort: q => q.OrderByDescending(c => c.ActiveAtUtc).ThenBy(c => c.Name));

        IQueryable<OverlayCampaign> ordered;

        if (string.Equals(request.SortBy, "overlayCount", StringComparison.OrdinalIgnoreCase))
        {
            ordered = request.SortDescending ? q.OrderByDescending(c => c.Overlays.Count()).ThenBy(c => c.Name) : q.OrderBy(c => c.Overlays.Count()).ThenBy(c => c.Name);
        }
        else if (string.Equals(request.SortBy, "stats", StringComparison.OrdinalIgnoreCase))
        {
            ordered = request.SortDescending ? q.OrderByDescending(c => c.Overlays.Sum(o => (int?)o.Views) ?? 0).ThenBy(c => c.Name) : q.OrderBy(c => c.Overlays.Sum(o => (int?)o.Views) ?? 0).ThenBy(c => c.Name);
        }
        else
        {
            ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
                defaultSort: q => q.OrderBy(c => c.Name)
            );
        }

        //var ordered = q.OrderByDescending(c => c.ActiveAtUtc).ThenBy(c => c.Name);
        var page = await PaginatedList<OverlayCampaign>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<OverlayCampaignDto>(page.Items.Select(OverlayCampaignDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

