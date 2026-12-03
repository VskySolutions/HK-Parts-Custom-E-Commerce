using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Active top-level components for the admin Layout menu (sub-components are reached from their parent entries, as in PHP).</summary>
public record GetCmsComponentMenuQuery : IRequest<IReadOnlyList<CmsComponentMenuItemDto>>;

public class GetCmsComponentMenuQueryHandler : IRequestHandler<GetCmsComponentMenuQuery, IReadOnlyList<CmsComponentMenuItemDto>>
{
    private readonly IApplicationDbContext _db;
    public GetCmsComponentMenuQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsComponentMenuItemDto>> Handle(GetCmsComponentMenuQuery request, CancellationToken ct)
        => await _db.CMSComponents.AsNoTracking().Where(c => c.IsActive && c.ParentId == null)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CmsComponentMenuItemDto { Id = c.Id, Alias = c.Alias, Name = c.Name, MenuIcon = c.MenuIcon })
            .ToListAsync(ct);
}

