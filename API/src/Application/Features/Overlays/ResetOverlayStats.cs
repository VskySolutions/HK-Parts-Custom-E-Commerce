using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

/// <summary>Zeroes an overlay's view and conversion counters (PHP overlaysReset).</summary>
public record ResetOverlayStatsCommand(Guid Id) : IRequest<OverlayDto>;

public class ResetOverlayStatsCommandHandler : IRequestHandler<ResetOverlayStatsCommand, OverlayDto>
{
    private readonly IApplicationDbContext _db;
    public ResetOverlayStatsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<OverlayDto> Handle(ResetOverlayStatsCommand request, CancellationToken ct)
    {
        var e = await _db.Overlays.FirstOrDefaultAsync(o => o.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(Overlay), request.Id);
        e.Views = 0;
        e.Conversions = 0;
        await _db.SaveChangesAsync(ct);
        return await new GetOverlayQueryHandler(_db).Handle(new GetOverlayQuery(e.Id), ct);
    }
}

