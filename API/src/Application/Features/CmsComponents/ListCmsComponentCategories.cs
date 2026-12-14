using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record ListCmsComponentCategoriesQuery(Guid ComponentId) : IRequest<IReadOnlyList<CmsComponentCategoryDto>>;

public class ListCmsComponentCategoriesQueryHandler : IRequestHandler<ListCmsComponentCategoriesQuery, IReadOnlyList<CmsComponentCategoryDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsComponentCategoriesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsComponentCategoryDto>> Handle(ListCmsComponentCategoriesQuery request, CancellationToken ct)
    {
        var rows = await _db.CMSComponentCategories.AsNoTracking()
            .Include(c => c.ImageMedia).Include(c => c.Image2Media)
            .Where(c => c.ComponentId == request.ComponentId)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new { C = c, Count = _db.CMSComponentEntries.Count(e => e.ComponentCategories.Any(x => x.CategoryId == c.Id)) })
            .ToListAsync(ct);
        var list = rows.Select(r => CmsComponentCategoryDto.From(r.C, r.Count)).ToList();
        await ComponentQuery.FillUploadsAsync(_db, list, ct);
        return list;
    }
}

