using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record GetOverlayQuery(Guid Id) : IRequest<OverlayDto>;

public class GetOverlayQueryHandler : IRequestHandler<GetOverlayQuery, OverlayDto>
{
    private readonly IApplicationDbContext _db;
    public GetOverlayQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<OverlayDto> Handle(GetOverlayQuery request, CancellationToken ct)
    {
        var o = await _db.Overlays.AsNoTracking().WithMedia().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(Overlay), request.Id);
        return OverlayDto.From(o);
    }
}

