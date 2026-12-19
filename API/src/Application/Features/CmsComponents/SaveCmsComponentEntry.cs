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
/// CMS pages (null lists leave links untouched; an empty list clears them). CategoryIds (PHP Categories tab) wins over
/// the single CategoryId; CategoryId is kept equal to the first category. A blank Alias is generated from the name.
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
    List<Guid>? PageIds = null,
    string? Alias = null,
    string? H1Tag = null,
    string? SummaryHeading = null,
    string? BodyHeading = null,
    List<Guid>? CategoryIds = null,
    Guid? ParentEntryId = null,
    string? Address1 = null,
    string? Address2 = null,
    string? City = null,
    string? State = null,
    string? Zip = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    List<CmsHoursDto>? Hours = null,
    Dictionary<string, string?>? Extra = null,
    List<Guid>? RelatedEntryIds = null) : IRequest<CmsComponentEntryDto>;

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
        RuleFor(x => x.Alias).MaximumLength(300);
        RuleFor(x => x.H1Tag).MaximumLength(300);
        RuleFor(x => x.SummaryHeading).MaximumLength(300);
        RuleFor(x => x.BodyHeading).MaximumLength(300);
        RuleFor(x => x.Address1).MaximumLength(300);
        RuleFor(x => x.Address2).MaximumLength(300);
        RuleFor(x => x.City).MaximumLength(150);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.Zip).MaximumLength(20);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Longitude.HasValue);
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
        var component = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(c => c.Id == r.ComponentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponent), r.ComponentId);

        // Sub-component entries belong to an entry of the parent component (PHP entry parent_id).
        Guid? parentEntryId = null;
        if (component.ParentId is { } parentComponentId)
        {
            if (r.ParentEntryId is { } pid)
            {
                if (!await _db.CMSComponentEntries.AnyAsync(x => x.Id == pid && x.ComponentId == parentComponentId, ct))
                    throw new NotFoundException(nameof(CMSComponentEntry), pid);
                parentEntryId = pid;
            }
            else if (r.Id is null)
                throw new ConflictException($"Entries of \"{component.Name}\" belong to an entry of its parent component - add them from the parent entry.");
        }
        var categoryIds = (r.CategoryIds ?? (r.CategoryId.HasValue ? new List<Guid> { r.CategoryId.Value } : new List<Guid>()))
            .Distinct().ToList();
        if (categoryIds.Count > 0)
        {
            var known = await _db.CMSComponentCategories
                .Where(c => categoryIds.Contains(c.Id) && c.ComponentId == r.ComponentId).Select(c => c.Id).ToListAsync(ct);
            var missing = categoryIds.FirstOrDefault(id => !known.Contains(id));
            if (missing != Guid.Empty) throw new NotFoundException(nameof(CMSComponentCategory), missing);
        }

        CMSComponentEntry e;
        if (r.Id is { } id)
        {
            e = await _db.CMSComponentEntries
                .Include(x => x.Products).Include(x => x.ProductCategories).Include(x => x.Pages).Include(x => x.ComponentCategories)
                .Include(x => x.Relations)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id && x.ComponentId == r.ComponentId, ct)
                ?? throw new NotFoundException(nameof(CMSComponentEntry), id);
        }
        else
        {
            var max = await _db.CMSComponentEntries.Where(x => x.ComponentId == r.ComponentId).MaxAsync(x => (int?)x.DisplayOrder, ct) ?? -1;
            e = new CMSComponentEntry { ComponentId = r.ComponentId, DisplayOrder = max + 1, ParentEntryId = parentEntryId };
            _db.CMSComponentEntries.Add(e);
        }

        e.CategoryId = categoryIds.Count > 0 ? categoryIds[0] : null;
        foreach (var link in e.ComponentCategories.Where(c => !categoryIds.Contains(c.CategoryId)).ToList())
            _db.CMSComponentEntryComponentCategories.Remove(link);
        foreach (var cid in categoryIds.Where(cid => e.ComponentCategories.All(c => c.CategoryId != cid)))
        {
            // A newly linked entry goes last in the category's own order (PHP "Sort Entries" per category).
            var last = await _db.CMSComponentEntryComponentCategories.Where(x => x.CategoryId == cid).MaxAsync(x => (int?)x.SortInCategory, ct) ?? -1;
            e.ComponentCategories.Add(new CMSComponentEntryComponentCategory { CategoryId = cid, SortInCategory = last + 1 });
        }
        // Category Sort = "Sort categories by entry": the entry's categories keep the order given (first = main category).
        foreach (var link in e.ComponentCategories)
            link.SortInEntry = component.SortByCategory == CmsCategorySort.CategoriesByEntry ? categoryIds.IndexOf(link.CategoryId) : 0;
        e.Name = r.Name.Trim();
        e.Alias = string.IsNullOrWhiteSpace(r.Alias) ? CmsComponentFields.ToAlias(e.Name) : CmsComponentFields.ToAlias(r.Alias);
        e.H1Tag = string.IsNullOrWhiteSpace(r.H1Tag) ? null : r.H1Tag.Trim();
        e.SummaryHeading = string.IsNullOrWhiteSpace(r.SummaryHeading) ? null : r.SummaryHeading.Trim();
        e.BodyHeading = string.IsNullOrWhiteSpace(r.BodyHeading) ? null : r.BodyHeading.Trim();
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
        if (parentEntryId.HasValue) e.ParentEntryId = parentEntryId;
        e.Address1 = Clean(r.Address1);
        e.Address2 = Clean(r.Address2);
        e.City = Clean(r.City);
        e.State = Clean(r.State);
        e.Zip = Clean(r.Zip);
        e.Latitude = r.Latitude;
        e.Longitude = r.Longitude;
        if (r.Hours is not null) e.HoursJson = CmsHours.Serialize(r.Hours);
        if (r.Extra is not null) e.ExtraJson = CmsExtraFields.SerializeValues(r.Extra, CmsExtraFields.EntryCatalog);

        if (r.RelatedEntryIds is not null)
        {
            // Only entries of the components set under Associations → Related Components can be linked.
            var relatedComponentIds = CmsRelatedComponents.Parse(component.RelatedComponentsJson).Select(x => x.ComponentId).ToList();
            var wanted = r.RelatedEntryIds.Where(x => x != e.Id).Distinct().ToList();
            var valid = await _db.CMSComponentEntries.Where(x => wanted.Contains(x.Id) && relatedComponentIds.Contains(x.ComponentId)).Select(x => x.Id).ToListAsync(ct);
            var ordered = wanted.Where(valid.Contains).ToList();
            foreach (var link in e.Relations.Where(x => !ordered.Contains(x.RelatedEntryId)).ToList())
                _db.CMSComponentEntryRelations.Remove(link);
            for (var i = 0; i < ordered.Count; i++)
            {
                var link = e.Relations.FirstOrDefault(x => x.RelatedEntryId == ordered[i]);
                if (link is null) e.Relations.Add(new CMSComponentEntryRelation { RelatedEntryId = ordered[i], DisplayOrder = i });
                else link.DisplayOrder = i;
            }
        }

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

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

