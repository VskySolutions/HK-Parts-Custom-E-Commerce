using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

/// <summary>Creates (Id null) or updates a marketing panel. New panels go to the end of the order.</summary>
public record SaveCmsMarketingPanelCommand(
    Guid? Id,
    string Name,
    string? CssClass = null,
    string? Caption = null,
    string? Url = null,
    string? UrlLabel = null,
    string? UrlTarget = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null,
    string? VideoUrl = null,
    string? Embed = null,
    Guid? UploadMediaId = null,
    DateTime? ActiveAtUtc = null,
    DateTime? ExpireAtUtc = null,
    int? DisplayOrder = null,
    bool IsActive = true) : IRequest<CmsMarketingPanelDto>;

public class SaveCmsMarketingPanelCommandValidator : AbstractValidator<SaveCmsMarketingPanelCommand>
{
    public SaveCmsMarketingPanelCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CssClass).MaximumLength(200);
        RuleFor(x => x.Url).MaximumLength(1000);
        RuleFor(x => x.UrlLabel).MaximumLength(200);
        RuleFor(x => x.UrlTarget).MaximumLength(20);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
        RuleFor(x => x.VideoUrl).MaximumLength(1000);
        RuleFor(x => x.ExpireAtUtc).GreaterThan(x => x.ActiveAtUtc!.Value)
            .When(x => x.ActiveAtUtc.HasValue && x.ExpireAtUtc.HasValue)
            .WithMessage("Expiration must be after the active date.");
    }
}

public class SaveCmsMarketingPanelCommandHandler : IRequestHandler<SaveCmsMarketingPanelCommand, CmsMarketingPanelDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsMarketingPanelCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsMarketingPanelDto> Handle(SaveCmsMarketingPanelCommand r, CancellationToken ct)
    {
        CMSMarketingPanel e;
        if (r.Id is { } id)
        {
            e = await _db.CMSMarketingPanels.FirstOrDefaultAsync(p => p.Id == id, ct)
                ?? throw new NotFoundException(nameof(CMSMarketingPanel), id);
        }
        else
        {
            var max = await _db.CMSMarketingPanels.MaxAsync(p => (int?)p.DisplayOrder, ct) ?? -1;
            e = new CMSMarketingPanel { DisplayOrder = max + 1 };
            _db.CMSMarketingPanels.Add(e);
        }

        e.Name = r.Name.Trim();
        e.CssClass = r.CssClass;
        e.Caption = r.Caption;
        e.Url = r.Url;
        e.UrlLabel = r.UrlLabel;
        e.UrlTarget = r.UrlTarget;
        e.ImageMediaId = r.ImageMediaId;
        e.ImageAlt = r.ImageAlt;
        e.Image2MediaId = r.Image2MediaId;
        e.Image2Alt = r.Image2Alt;
        e.VideoUrl = r.VideoUrl;
        e.Embed = r.Embed;
        e.UploadMediaId = r.UploadMediaId;
        e.ActiveAtUtc = r.ActiveAtUtc;
        e.ExpireAtUtc = r.ExpireAtUtc;
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;

        await _db.SaveChangesAsync(ct);
        return await new GetCmsMarketingPanelQueryHandler(_db).Handle(new GetCmsMarketingPanelQuery(e.Id), ct);
    }
}

