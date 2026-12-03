using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>A component by id or by alias (exactly one should be supplied).</summary>
public record GetCmsComponentQuery(Guid? Id = null, string? Alias = null) : IRequest<CmsComponentDto>;

public class GetCmsComponentQueryHandler : IRequestHandler<GetCmsComponentQuery, CmsComponentDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsComponentQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentDto> Handle(GetCmsComponentQuery request, CancellationToken ct)
    {
        var q = _db.CMSComponents.AsNoTracking();
        q = request.Id is { } id ? q.Where(c => c.Id == id) : q.Where(c => c.Alias == (request.Alias ?? string.Empty));
        var row = await q.Select(c => new { C = c, Entries = c.Entries.Count(), Categories = c.Categories.Count(), ParentName = c.Parent != null ? c.Parent.Name : null, ParentAlias = c.Parent != null ? c.Parent.Alias : null }).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(CMSComponent), (object?)request.Id ?? request.Alias ?? string.Empty);
        var dto = CmsComponentDto.From(row.C, row.Entries, row.Categories);
        dto.ParentName = row.ParentName;
        dto.ParentAlias = row.ParentAlias;
        dto.Children = await _db.CMSComponents.AsNoTracking().Where(c => c.ParentId == row.C.Id && c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CmsComponentMenuItemDto { Id = c.Id, Alias = c.Alias, Name = c.Name, MenuIcon = c.MenuIcon })
            .ToListAsync(ct);
        return dto;
    }
}

