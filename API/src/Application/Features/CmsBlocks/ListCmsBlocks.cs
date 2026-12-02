using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

public record ListCmsBlocksQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? IsActive = null,
    string? SortBy = null, bool SortDescending = false) : IRequest<PaginatedList<CmsBlockDto>>;

public class ListCmsBlocksQueryHandler : IRequestHandler<ListCmsBlocksQuery, PaginatedList<CmsBlockDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = "Name", ["alias"] = "Alias", ["isActive"] = "IsActive", ["updatedOnUtc"] = "UpdatedOnUtc",
    };

    private readonly IApplicationDbContext _db;
    public ListCmsBlocksQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsBlockDto>> Handle(ListCmsBlocksQuery request, CancellationToken ct)
    {
        IQueryable<CMSContentBlock> q = _db.CMSContentBlocks.AsNoTracking().Include(b => b.ImageMedia);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(b => b.Name.Contains(term) || b.Alias.Contains(term));
        }
        if (request.IsActive.HasValue) q = q.Where(b => b.IsActive == request.IsActive.Value);

        var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap, defaultSort: x => x.OrderBy(b => b.Name));
        var page = await PaginatedList<CMSContentBlock>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<CmsBlockDto>(page.Items.Select(CmsBlockDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

