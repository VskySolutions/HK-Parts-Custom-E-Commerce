using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

/// <summary>
/// Creates (Id null) or updates a widget and syncs its page placements (null leaves them untouched). A newly
/// placed page puts the widget last on that page.
/// </summary>
public record SaveCmsWidgetCommand(
    Guid? Id,
    string Name,
    Guid? ComponentId = null,
    string? Title = null,
    string? Summary = null,
    string? Body = null,
    string? CssClass = null,
    string? Template = null,
    bool FeaturedOnly = false,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null,
    string? Embed = null,
    string? Styles = null,
    string? Scripts = null,
    string? OrderBy = null,
    bool OrderDescending = false,
    int Limit = 100,
    int? DisplayOrder = null,
    bool IsActive = true,
    List<CmsWidgetPageInput>? Pages = null) : IRequest<CmsWidgetDto>;

public class SaveCmsWidgetCommandValidator : AbstractValidator<SaveCmsWidgetCommand>
{
    private static readonly string[] Orders = { "", "sort", "name", "date", "created", "random" };

    public SaveCmsWidgetCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Title).MaximumLength(300);
        RuleFor(x => x.CssClass).MaximumLength(200);
        RuleFor(x => x.Template).MaximumLength(150);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
        RuleFor(x => x.OrderBy).Must(o => Orders.Contains(o ?? string.Empty))
            .WithMessage("Order by must be one of: sort, name, date, created, random.");
        RuleFor(x => x.Limit).InclusiveBetween(1, 500);
        RuleForEach(x => x.Pages).ChildRules(p =>
        {
            p.RuleFor(x => x.PageId).NotEmpty();
            p.RuleFor(x => x.Heading).MaximumLength(300);
            p.RuleFor(x => x.CssClass).MaximumLength(200);
            p.RuleFor(x => x.Location).Must(l => string.IsNullOrWhiteSpace(l) || CmsWidgetLocations.All.Contains(l))
                .WithMessage("Location must be one of: " + string.Join(", ", CmsWidgetLocations.All) + ".");
        });
    }
}

public class SaveCmsWidgetCommandHandler : IRequestHandler<SaveCmsWidgetCommand, CmsWidgetDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsWidgetCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsWidgetDto> Handle(SaveCmsWidgetCommand r, CancellationToken ct)
    {
        if (r.ComponentId.HasValue && !await _db.CMSComponents.AnyAsync(c => c.Id == r.ComponentId, ct))
            throw new NotFoundException(nameof(CMSComponent), r.ComponentId.Value);

        CMSWidget e;
        if (r.Id is { } id)
        {
            e = await _db.CMSWidgets.Include(w => w.Pages).FirstOrDefaultAsync(w => w.Id == id, ct)
                ?? throw new NotFoundException(nameof(CMSWidget), id);
        }
        else
        {
            var max = await _db.CMSWidgets.MaxAsync(w => (int?)w.DisplayOrder, ct) ?? -1;
            e = new CMSWidget { DisplayOrder = max + 1 };
            _db.CMSWidgets.Add(e);
        }

        e.ComponentId = r.ComponentId;
        e.Name = r.Name.Trim();
        e.Title = r.Title;
        e.Summary = r.Summary;
        e.Body = r.Body;
        e.CssClass = r.CssClass;
        e.Template = string.IsNullOrWhiteSpace(r.Template) ? null : r.Template.Trim();
        e.FeaturedOnly = r.FeaturedOnly;
        e.ImageMediaId = r.ImageMediaId;
        e.ImageAlt = r.ImageAlt;
        e.Image2MediaId = r.Image2MediaId;
        e.Image2Alt = r.Image2Alt;
        e.Embed = r.Embed;
        e.Styles = r.Styles;
        e.Scripts = r.Scripts;
        e.OrderBy = string.IsNullOrWhiteSpace(r.OrderBy) ? null : r.OrderBy;
        e.OrderDescending = r.OrderDescending;
        e.Limit = r.Limit;
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;

        if (r.Pages is not null)
        {
            var inputs = r.Pages.GroupBy(p => p.PageId).Select(g => g.First()).ToList();
            var wanted = inputs.Select(p => p.PageId).ToList();
            var valid = await _db.CMSPages.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);

            foreach (var link in e.Pages.Where(p => !valid.Contains(p.PageId)).ToList())
                _db.CMSWidgetPages.Remove(link);

            foreach (var input in inputs.Where(i => valid.Contains(i.PageId)))
            {
                var link = e.Pages.FirstOrDefault(p => p.PageId == input.PageId);
                if (link is null)
                {
                    var max = await _db.CMSWidgetPages.Where(p => p.PageId == input.PageId).MaxAsync(p => (int?)p.DisplayOrder, ct) ?? -1;
                    link = new CMSWidgetPage { PageId = input.PageId, DisplayOrder = max + 1 };
                    e.Pages.Add(link);
                }
                link.Heading = string.IsNullOrWhiteSpace(input.Heading) ? null : input.Heading.Trim();
                link.Summary = string.IsNullOrWhiteSpace(input.Summary) ? null : input.Summary;
                link.CssClass = string.IsNullOrWhiteSpace(input.CssClass) ? null : input.CssClass.Trim();
                link.Location = string.IsNullOrWhiteSpace(input.Location) ? CmsWidgetLocations.AfterContent : input.Location.Trim();
            }
        }

        await _db.SaveChangesAsync(ct);
        return await new GetCmsWidgetQueryHandler(_db).Handle(new GetCmsWidgetQuery(e.Id), ct);
    }
}

