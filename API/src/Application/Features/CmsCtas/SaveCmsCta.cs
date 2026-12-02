using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

/// <summary>
/// Creates (Id null) or updates a CTA and syncs the pages it shows on. A page that is newly linked puts the
/// CTA last on that page; pages kept keep their order.
/// </summary>
public record SaveCmsCtaCommand(
    Guid? Id,
    string Name,
    string? Title = null,
    string? Body = null,
    string? Url = null,
    string? UrlLabel = null,
    string? UrlTarget = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null,
    string? CssClass = null,
    string? Location = null,
    DateTime? ActiveAtUtc = null,
    DateTime? ExpireAtUtc = null,
    int? DisplayOrder = null,
    bool IsActive = true,
    List<Guid>? PageIds = null) : IRequest<CmsCtaDto>;

public class SaveCmsCtaCommandValidator : AbstractValidator<SaveCmsCtaCommand>
{
    public SaveCmsCtaCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Title).MaximumLength(300);
        RuleFor(x => x.Url).MaximumLength(1000);
        RuleFor(x => x.UrlLabel).MaximumLength(200);
        RuleFor(x => x.UrlTarget).MaximumLength(20);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
        RuleFor(x => x.CssClass).MaximumLength(200);
        RuleFor(x => x.Location).MaximumLength(100);
        RuleFor(x => x.ExpireAtUtc).GreaterThan(x => x.ActiveAtUtc!.Value)
            .When(x => x.ActiveAtUtc.HasValue && x.ExpireAtUtc.HasValue)
            .WithMessage("Expiration must be after the active date.");
    }
}

public class SaveCmsCtaCommandHandler : IRequestHandler<SaveCmsCtaCommand, CmsCtaDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsCtaCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsCtaDto> Handle(SaveCmsCtaCommand r, CancellationToken ct)
    {
        CMSCta e;
        if (r.Id is { } id)
        {
            e = await _db.CMSCtas.Include(c => c.Pages).FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException(nameof(CMSCta), id);
        }
        else
        {
            var max = await _db.CMSCtas.MaxAsync(c => (int?)c.DisplayOrder, ct) ?? -1;
            e = new CMSCta { DisplayOrder = max + 1 };
            _db.CMSCtas.Add(e);
        }

        e.Name = r.Name.Trim();
        e.Title = r.Title;
        e.Body = r.Body;
        e.Url = r.Url;
        e.UrlLabel = r.UrlLabel;
        e.UrlTarget = r.UrlTarget;
        e.ImageMediaId = r.ImageMediaId;
        e.ImageAlt = r.ImageAlt;
        e.Image2MediaId = r.Image2MediaId;
        e.Image2Alt = r.Image2Alt;
        e.CssClass = r.CssClass;
        e.Location = string.IsNullOrWhiteSpace(r.Location) ? null : r.Location.Trim();
        e.ActiveAtUtc = r.ActiveAtUtc;
        e.ExpireAtUtc = r.ExpireAtUtc;
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;

        if (r.PageIds is not null)
        {
            var wanted = r.PageIds.Distinct().ToList();
            var valid = await _db.CMSPages.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);

            foreach (var link in e.Pages.Where(p => !valid.Contains(p.PageId)).ToList())
                _db.CMSCtaPages.Remove(link);

            foreach (var pageId in valid.Where(pid => e.Pages.All(p => p.PageId != pid)))
            {
                var max = await _db.CMSCtaPages.Where(p => p.PageId == pageId).MaxAsync(p => (int?)p.DisplayOrder, ct) ?? -1;
                e.Pages.Add(new CMSCtaPage { PageId = pageId, DisplayOrder = max + 1 });
            }
        }

        await _db.SaveChangesAsync(ct);
        return await new GetCmsCtaQueryHandler(_db).Handle(new GetCmsCtaQuery(e.Id), ct);
    }
}

