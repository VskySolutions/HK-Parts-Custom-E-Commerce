using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Active components for the admin Layout menu.</summary>
public record GetCmsComponentMenuQuery : IRequest<IReadOnlyList<CmsComponentMenuItemDto>>;

public class GetCmsComponentMenuQueryHandler : IRequestHandler<GetCmsComponentMenuQuery, IReadOnlyList<CmsComponentMenuItemDto>>
{
    private readonly IApplicationDbContext _db;
    public GetCmsComponentMenuQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsComponentMenuItemDto>> Handle(GetCmsComponentMenuQuery request, CancellationToken ct)
        => await _db.CMSComponents.AsNoTracking().Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CmsComponentMenuItemDto { Alias = c.Alias, Name = c.Name, MenuIcon = c.MenuIcon })
            .ToListAsync(ct);
}

