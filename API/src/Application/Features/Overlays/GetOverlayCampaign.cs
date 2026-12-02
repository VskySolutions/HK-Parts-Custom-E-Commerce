using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record GetOverlayCampaignQuery(Guid Id) : IRequest<OverlayCampaignDto>;

public class GetOverlayCampaignQueryHandler : IRequestHandler<GetOverlayCampaignQuery, OverlayCampaignDto>
{
    private readonly IApplicationDbContext _db;
    public GetOverlayCampaignQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<OverlayCampaignDto> Handle(GetOverlayCampaignQuery request, CancellationToken ct)
    {
        var c = await _db.OverlayCampaigns.AsNoTracking().WithDetails().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(OverlayCampaign), request.Id);
        return OverlayCampaignDto.From(c);
    }
}

