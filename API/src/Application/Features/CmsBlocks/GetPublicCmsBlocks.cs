using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

/// <summary>Storefront: active blocks by alias (one or many, comma separated). Unknown aliases are skipped.</summary>
public record GetPublicCmsBlocksQuery(IReadOnlyList<string> Aliases) : IRequest<IReadOnlyList<CmsBlockPublicDto>>;

public class GetPublicCmsBlocksQueryHandler : IRequestHandler<GetPublicCmsBlocksQuery, IReadOnlyList<CmsBlockPublicDto>>
{
    private readonly IApplicationDbContext _db;
    public GetPublicCmsBlocksQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsBlockPublicDto>> Handle(GetPublicCmsBlocksQuery request, CancellationToken ct)
    {
        var aliases = request.Aliases.Select(a => a.Trim()).Where(a => a.Length > 0).Distinct().Take(50).ToList();
        if (aliases.Count == 0) return Array.Empty<CmsBlockPublicDto>();

        return await _db.CMSContentBlocks.AsNoTracking()
            .Where(b => b.IsActive && aliases.Contains(b.Alias))
            .Select(b => new CmsBlockPublicDto
            {
                Alias = b.Alias,
                Name = b.Name,
                Body = b.Body,
                ImageUrl = b.ImageMedia != null ? b.ImageMedia.Url : null,
                ImageAlt = b.ImageAlt,
            })
            .ToListAsync(ct);
    }
}
