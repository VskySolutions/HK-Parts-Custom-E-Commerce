using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record ListOverlaysQuery(Guid CampaignId) : IRequest<IReadOnlyList<OverlayDto>>;

public class ListOverlaysQueryHandler : IRequestHandler<ListOverlaysQuery, IReadOnlyList<OverlayDto>>
{
    private readonly IApplicationDbContext _db;
    public ListOverlaysQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<OverlayDto>> Handle(ListOverlaysQuery request, CancellationToken ct)
    {
        var rows = await _db.Overlays.AsNoTracking().WithMedia()
            .Where(o => o.CampaignId == request.CampaignId)
            .OrderBy(o => o.CreatedOnUtc)
            .ToListAsync(ct);
        return rows.Select(OverlayDto.From).ToList();
    }
}

