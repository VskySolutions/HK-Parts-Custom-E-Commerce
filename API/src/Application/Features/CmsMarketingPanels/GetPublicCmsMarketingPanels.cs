using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

/// <summary>Storefront: active, in-window panels in display order.</summary>
public record GetPublicCmsMarketingPanelsQuery(int Limit = 50) : IRequest<IReadOnlyList<CmsMarketingPanelDto>>;

public class GetPublicCmsMarketingPanelsQueryHandler : IRequestHandler<GetPublicCmsMarketingPanelsQuery, IReadOnlyList<CmsMarketingPanelDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicCmsMarketingPanelsQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CmsMarketingPanelDto>> Handle(GetPublicCmsMarketingPanelsQuery request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var rows = await _db.CMSMarketingPanels.AsNoTracking().WithMedia()
            .Where(p => p.IsActive
                && (p.ActiveAtUtc == null || p.ActiveAtUtc <= now)
                && (p.ExpireAtUtc == null || p.ExpireAtUtc > now))
            .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name)
            .Take(Math.Clamp(request.Limit, 1, 200))
            .ToListAsync(ct);
        return rows.Select(CmsMarketingPanelDto.From).ToList();
    }
}
