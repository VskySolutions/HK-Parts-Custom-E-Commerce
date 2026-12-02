using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

/// <summary>Soft-deletes a campaign with its overlays.</summary>
public record DeleteOverlayCampaignCommand(Guid Id) : IRequest;

public class DeleteOverlayCampaignCommandHandler : IRequestHandler<DeleteOverlayCampaignCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteOverlayCampaignCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteOverlayCampaignCommand request, CancellationToken ct)
    {
        var e = await _db.OverlayCampaigns.Include(c => c.Overlays).Include(c => c.Pages)
            .AsSplitQuery().FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (e is null) return;
        _db.OverlayCampaignPages.RemoveRange(e.Pages);
        _db.Overlays.RemoveRange(e.Overlays);
        _db.OverlayCampaigns.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

