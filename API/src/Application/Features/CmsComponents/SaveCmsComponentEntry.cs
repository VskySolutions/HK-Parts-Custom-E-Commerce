using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>
/// Creates (Id null) or updates an entry of a component and syncs its linked products, catalog categories and
/// CMS pages (null lists leave links untouched; an empty list clears them).
/// </summary>
public record SaveCmsComponentEntryCommand(
    Guid? Id,
    Guid ComponentId,
    string Name,
    Guid? CategoryId = null,
    string? Slug = null,
    string? Subtitle = null,
    DateTime? Date = null,
    DateTime? Date2 = null,
    string? VideoUrl = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null,
    string? Url = null,
    string? UrlLabel = null,
    string? UrlTarget = null,
    Guid? DocumentMediaId = null,
    string? Summary = null,
    string? Body = null,
    string? Email = null,
    string? Phone = null,
    bool AltYn = false,
    string? Alt1 = null,
    string? Alt2 = null,
    string? Alt3 = null,
    string? Alt4 = null,
    string? Tags = null,
    bool IsFeatured = false,
    DateTime? ActiveAtUtc = null,
    DateTime? ExpireAtUtc = null,
    int? DisplayOrder = null,
    bool IsActive = true,
    List<Guid>? ProductIds = null,
    List<Guid>? ProductCategoryIds = null,
    List<Guid>? PageIds = null) : IRequest<CmsComponentEntryDto>;

public class SaveCmsComponentEntryCommandValidator : AbstractValidator<SaveCmsComponentEntryCommand>
{
    public SaveCmsComponentEntryCommandValidator()
    {
        RuleFor(x => x.ComponentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Slug).MaximumLength(300);
        RuleFor(x => x.Subtitle).MaximumLength(500);
        RuleFor(x => x.VideoUrl).MaximumLength(1000);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
        RuleFor(x => x.Url).MaximumLength(1000);
        RuleFor(x => x.UrlLabel).MaximumLength(200);
        RuleFor(x => x.UrlTarget).MaximumLength(20);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Alt1).MaximumLength(500);
        RuleFor(x => x.Alt2).MaximumLength(500);
        RuleFor(x => x.Alt3).MaximumLength(500);
        RuleFor(x => x.Alt4).MaximumLength(500);
        RuleFor(x => x.Tags).MaximumLength(1000);
        RuleFor(x => x.ExpireAtUtc).GreaterThan(x => x.ActiveAtUtc!.Value)
            .When(x => x.ActiveAtUtc.HasValue && x.ExpireAtUtc.HasValue)
            .WithMessage("Expiration must be after the active date.");
    }
}

public class SaveCmsComponentEntryCommandHandler : IRequestHandler<SaveCmsComponentEntryCommand, CmsComponentEntryDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsComponentEntryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentEntryDto> Handle(SaveCmsComponentEntryCommand r, CancellationToken ct)
    {
        if (!await _db.CMSComponents.AnyAsync(c => c.Id == r.ComponentId, ct))
            throw new NotFoundException(nameof(CMSComponent), r.ComponentId);
        if (r.CategoryId.HasValue && !await _db.CMSComponentCategories.AnyAsync(c => c.Id == r.CategoryId && c.ComponentId == r.ComponentId, ct))
            throw new NotFoundException(nameof(CMSComponentCategory), r.CategoryId.Value);

        CMSComponentEntry e;
        if (r.Id is { } id)
        {
            e = await _db.CMSComponentEntries
                .Include(x => x.Products).Include(x => x.ProductCategories).Include(x => x.Pages)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id && x.ComponentId == r.ComponentId, ct)
                ?? throw new NotFoundException(nameof(CMSComponentEntry), id);
        }
        else
        {
            var max = await _db.CMSComponentEntries.Where(x => x.ComponentId == r.ComponentId).MaxAsync(x => (int?)x.DisplayOrder, ct) ?? -1;
            e = new CMSComponentEntry { ComponentId = r.ComponentId, DisplayOrder = max + 1 };
            _db.CMSComponentEntries.Add(e);
        }

        e.CategoryId = r.CategoryId;
        e.Name = r.Name.Trim();
        e.Slug = string.IsNullOrWhiteSpace(r.Slug) ? null : r.Slug.Trim();
        e.Subtitle = r.Subtitle;
        e.Date = r.Date;
        e.Date2 = r.Date2;
        e.VideoUrl = r.VideoUrl;
        e.ImageMediaId = r.ImageMediaId;
        e.ImageAlt = r.ImageAlt;
        e.Image2MediaId = r.Image2MediaId;
        e.Image2Alt = r.Image2Alt;
        e.Url = r.Url;
        e.UrlLabel = r.UrlLabel;
        e.UrlTarget = r.UrlTarget;
        e.DocumentMediaId = r.DocumentMediaId;
        e.Summary = r.Summary;
        e.Body = r.Body;
        e.Email = r.Email;
        e.Phone = r.Phone;
        e.AltYn = r.AltYn;
        e.Alt1 = r.Alt1;
        e.Alt2 = r.Alt2;
        e.Alt3 = r.Alt3;
        e.Alt4 = r.Alt4;
        e.Tags = r.Tags;
        e.IsFeatured = r.IsFeatured;
        e.ActiveAtUtc = r.ActiveAtUtc;
        e.ExpireAtUtc = r.ExpireAtUtc;
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;

        if (r.ProductIds is not null)
        {
            var wanted = r.ProductIds.Distinct().ToList();
            var valid = await _db.Products.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);
            var ordered = wanted.Where(valid.Contains).ToList();
            foreach (var link in e.Products.Where(p => !ordered.Contains(p.ProductId)).ToList())
                _db.CMSComponentEntryProducts.Remove(link);
            for (var i = 0; i < ordered.Count; i++)
            {
                var link = e.Products.FirstOrDefault(p => p.ProductId == ordered[i]);
                if (link is null) e.Products.Add(new CMSComponentEntryProduct { ProductId = ordered[i], DisplayOrder = i });
                else link.DisplayOrder = i;
            }
        }

        if (r.ProductCategoryIds is not null)
        {
            var wanted = r.ProductCategoryIds.Distinct().ToList();
            var valid = await _db.Categories.Where(c => wanted.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
            foreach (var link in e.ProductCategories.Where(c => !valid.Contains(c.CategoryId)).ToList())
                _db.CMSComponentEntryCategories.Remove(link);
            foreach (var cid in valid.Where(cid => e.ProductCategories.All(c => c.CategoryId != cid)))
                e.ProductCategories.Add(new CMSComponentEntryCategory { CategoryId = cid });
        }

        if (r.PageIds is not null)
        {
            var wanted = r.PageIds.Distinct().ToList();
            var valid = await _db.CMSPages.Where(p => wanted.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);
            foreach (var link in e.Pages.Where(p => !valid.Contains(p.PageId)).ToList())
                _db.CMSComponentEntryPages.Remove(link);
            foreach (var pid in valid.Where(pid => e.Pages.All(p => p.PageId != pid)))
            {
                var max = await _db.CMSComponentEntryPages.Where(p => p.PageId == pid).MaxAsync(p => (int?)p.DisplayOrder, ct) ?? -1;
                e.Pages.Add(new CMSComponentEntryPage { PageId = pid, DisplayOrder = max + 1 });
            }
        }

        await _db.SaveChangesAsync(ct);
        return await new GetCmsComponentEntryQueryHandler(_db).Handle(new GetCmsComponentEntryQuery(e.Id), ct);
    }
}

