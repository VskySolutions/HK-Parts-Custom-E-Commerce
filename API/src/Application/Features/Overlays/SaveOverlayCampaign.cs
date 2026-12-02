using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

/// <summary>Creates (Id null) or updates a campaign and syncs its target pages (null leaves them untouched).</summary>
public record SaveOverlayCampaignCommand(
    Guid? Id,
    string Name,
    DateTime ActiveAtUtc,
    string Type = "custom",
    int CookieLifeDays = 30,
    string DelayType = "none",
    int DelaySeconds = 0,
    int DelayPageViews = 0,
    string? Sequence = null,
    bool LoginRequired = false,
    int Targeting = 1,
    string? ActiveFlag = null,
    string? UrlWhitelist = null,
    string? UrlBlacklist = null,
    DateTime? ExpireAtUtc = null,
    bool IsActive = true,
    List<Guid>? PageIds = null) : IRequest<OverlayCampaignDto>;

public class SaveOverlayCampaignCommandValidator : AbstractValidator<SaveOverlayCampaignCommand>
{
    public SaveOverlayCampaignCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ActiveAtUtc).NotEmpty();
        RuleFor(x => x.Type).Must(t => OverlayOptions.CampaignTypes.Contains(t)).WithMessage("Unknown campaign type.");
        RuleFor(x => x.DelayType).Must(t => OverlayOptions.DelayTypes.Contains(t)).WithMessage("Unknown delay type.");
        RuleFor(x => x.CookieLifeDays).InclusiveBetween(0, 3650);
        RuleFor(x => x.DelaySeconds).InclusiveBetween(0, 86400);
        RuleFor(x => x.DelayPageViews).InclusiveBetween(0, 1000);
        RuleFor(x => x.Sequence).MaximumLength(500)
            .Matches(@"^[\d,\s]*$").WithMessage("Sequence must be comma-separated page-view numbers.");
        RuleFor(x => x.Targeting).InclusiveBetween(0, 2);
        RuleFor(x => x.ActiveFlag).NotEmpty().When(x => x.Targeting == 2).WithMessage("Enter the template flag.");
        RuleFor(x => x.ActiveFlag).MaximumLength(200);
        RuleFor(x => x.ExpireAtUtc).GreaterThan(x => x.ActiveAtUtc)
            .When(x => x.ExpireAtUtc.HasValue).WithMessage("Expiration must be after the active date.");
    }
}

public class SaveOverlayCampaignCommandHandler : IRequestHandler<SaveOverlayCampaignCommand, OverlayCampaignDto>
{
    private readonly IApplicationDbContext _db;
    public SaveOverlayCampaignCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<OverlayCampaignDto> Handle(SaveOverlayCampaignCommand r, CancellationToken ct)
    {
        OverlayCampaign e;
        if (r.Id is { } id)
        {
            e = await _db.OverlayCampaigns.Include(c => c.Pages).FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException(nameof(OverlayCampaign), id);
        }
        else
        {
            e = new OverlayCampaign();
            _db.OverlayCampaigns.Add(e);
        }

        e.Name = r.Name.Trim();
        e.Type = r.Type;
        e.CookieLifeDays = r.CookieLifeDays;
        e.DelayType = r.DelayType;
        e.DelaySeconds = r.DelaySeconds;
        e.DelayPageViews = r.DelayPageViews;
        e.Sequence = string.IsNullOrWhiteSpace(r.Sequence) ? null : r.Sequence.Trim();
        e.LoginRequired = r.LoginRequired;
        e.Targeting = r.Targeting;
        e.ActiveFlag = string.IsNullOrWhiteSpace(r.ActiveFlag) ? null : r.ActiveFlag.Trim();
        e.UrlWhitelist = r.UrlWhitelist;
        e.UrlBlacklist = r.UrlBlacklist;
        e.ActiveAtUtc = r.ActiveAtUtc;
        e.ExpireAtUtc = r.ExpireAtUtc;
        e.IsActive = r.IsActive;

        if (r.PageIds is not null)
        {
            var wanted = r.PageIds.Distinct().ToList();
            var valid = await _db.CMSPages.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);
            foreach (var link in e.Pages.Where(p => !valid.Contains(p.PageId)).ToList())
                _db.OverlayCampaignPages.Remove(link);
            foreach (var pid in valid.Where(pid => e.Pages.All(p => p.PageId != pid)))
                e.Pages.Add(new OverlayCampaignPage { PageId = pid });
        }

        await _db.SaveChangesAsync(ct);
        return await new GetOverlayCampaignQueryHandler(_db).Handle(new GetOverlayCampaignQuery(e.Id), ct);
    }
}

