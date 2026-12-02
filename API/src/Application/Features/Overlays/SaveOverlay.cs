using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record SaveOverlayCommand(
    Guid? Id,
    Guid CampaignId,
    string Name,
    string Template = "custom",
    bool CloseShow = true,
    bool CloseOffClick = true,
    string? CloseLinkText = null,
    string? Trigger = null,
    string? ScrollTo = null,
    string? ClickTracking = null,
    string Screens = "desktop_mobile",
    int? AgeRestriction = null,
    string? BannerHeight = null,
    string? MaskColor = null,
    string? BodyColor = null,
    string? BodyBorder = null,
    string? BodyBorderRadius = null,
    string? BodyMaxWidth = null,
    string? BodyTextColor = null,
    string? BodyHeadersColor = null,
    string? BodyLinkColor = null,
    string? Styles = null,
    string? Url = null,
    string? CssClass = null,
    string? Body = null,
    Guid? BackgroundImageMediaId = null,
    Guid? MainImageMediaId = null,
    bool IsActive = true) : IRequest<OverlayDto>;

public class SaveOverlayCommandValidator : AbstractValidator<SaveOverlayCommand>
{
    public SaveOverlayCommandValidator()
    {
        RuleFor(x => x.CampaignId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Template).Must(t => OverlayOptions.CampaignTypes.Contains(t)).WithMessage("Unknown template.");
        RuleFor(x => x.Screens).Must(s => OverlayOptions.Screens.Contains(s)).WithMessage("Unknown screens option.");
        RuleFor(x => x.AgeRestriction).InclusiveBetween(1, 120).When(x => x.AgeRestriction.HasValue);
        RuleFor(x => x.CloseLinkText).MaximumLength(200);
        RuleFor(x => x.Trigger).MaximumLength(200);
        RuleFor(x => x.ScrollTo).MaximumLength(50);
        RuleFor(x => x.BannerHeight).MaximumLength(50);
        RuleFor(x => x.MaskColor).MaximumLength(50);
        RuleFor(x => x.BodyColor).MaximumLength(50);
        RuleFor(x => x.BodyBorder).MaximumLength(100);
        RuleFor(x => x.BodyBorderRadius).MaximumLength(50);
        RuleFor(x => x.BodyMaxWidth).MaximumLength(50);
        RuleFor(x => x.BodyTextColor).MaximumLength(50);
        RuleFor(x => x.BodyHeadersColor).MaximumLength(50);
        RuleFor(x => x.BodyLinkColor).MaximumLength(50);
        RuleFor(x => x.Url).MaximumLength(1000);
        RuleFor(x => x.CssClass).MaximumLength(200);
    }
}

public class SaveOverlayCommandHandler : IRequestHandler<SaveOverlayCommand, OverlayDto>
{
    private readonly IApplicationDbContext _db;
    public SaveOverlayCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<OverlayDto> Handle(SaveOverlayCommand r, CancellationToken ct)
    {
        if (!await _db.OverlayCampaigns.AnyAsync(c => c.Id == r.CampaignId, ct))
            throw new NotFoundException(nameof(OverlayCampaign), r.CampaignId);

        Overlay e;
        if (r.Id is { } id)
        {
            e = await _db.Overlays.FirstOrDefaultAsync(o => o.Id == id && o.CampaignId == r.CampaignId, ct)
                ?? throw new NotFoundException(nameof(Overlay), id);
        }
        else
        {
            e = new Overlay { CampaignId = r.CampaignId };
            _db.Overlays.Add(e);
        }

        e.Name = r.Name.Trim();
        e.Template = r.Template;
        e.CloseShow = r.CloseShow;
        e.CloseOffClick = r.CloseOffClick;
        e.CloseLinkText = r.CloseLinkText;
        e.Trigger = r.Trigger;
        e.ScrollTo = r.ScrollTo;
        e.ClickTracking = r.ClickTracking;
        e.Screens = r.Screens;
        e.AgeRestriction = r.AgeRestriction;
        e.BannerHeight = r.BannerHeight;
        e.MaskColor = r.MaskColor;
        e.BodyColor = r.BodyColor;
        e.BodyBorder = r.BodyBorder;
        e.BodyBorderRadius = r.BodyBorderRadius;
        e.BodyMaxWidth = r.BodyMaxWidth;
        e.BodyTextColor = r.BodyTextColor;
        e.BodyHeadersColor = r.BodyHeadersColor;
        e.BodyLinkColor = r.BodyLinkColor;
        e.Styles = r.Styles;
        e.Url = r.Url;
        e.CssClass = r.CssClass;
        e.Body = r.Body;
        e.BackgroundImageMediaId = r.BackgroundImageMediaId;
        e.MainImageMediaId = r.MainImageMediaId;
        e.IsActive = r.IsActive;

        await _db.SaveChangesAsync(ct);
        return await new GetOverlayQueryHandler(_db).Handle(new GetOverlayQuery(e.Id), ct);
    }
}

