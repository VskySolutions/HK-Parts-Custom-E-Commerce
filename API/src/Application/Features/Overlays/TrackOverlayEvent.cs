using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

/// <summary>Storefront: counts an overlay view or conversion (atomic SQL increment; unknown ids are ignored).</summary>
public record TrackOverlayEventCommand(Guid OverlayId, bool Conversion) : IRequest;

public class TrackOverlayEventCommandHandler : IRequestHandler<TrackOverlayEventCommand>
{
    private readonly IApplicationDbContext _db;
    public TrackOverlayEventCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(TrackOverlayEventCommand request, CancellationToken ct)
    {
        var q = _db.Overlays.Where(o => o.Id == request.OverlayId && o.IsActive);
        if (request.Conversion)
            await q.ExecuteUpdateAsync(s => s.SetProperty(o => o.Conversions, o => o.Conversions + 1), ct);
        else
            await q.ExecuteUpdateAsync(s => s.SetProperty(o => o.Views, o => o.Views + 1), ct);
    }
}
