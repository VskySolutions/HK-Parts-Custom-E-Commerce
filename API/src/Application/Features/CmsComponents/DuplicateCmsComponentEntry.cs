using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Copies an entry (fields and links) as an inactive "(copy)" placed after the original — PHP duplicate-entry.</summary>
public record DuplicateCmsComponentEntryCommand(Guid Id) : IRequest<CmsComponentEntryDto>;

public class DuplicateCmsComponentEntryCommandHandler : IRequestHandler<DuplicateCmsComponentEntryCommand, CmsComponentEntryDto>
{
    private readonly IApplicationDbContext _db;
    public DuplicateCmsComponentEntryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentEntryDto> Handle(DuplicateCmsComponentEntryCommand request, CancellationToken ct)
    {
        var s = await _db.CMSComponentEntries.AsNoTracking()
            .Include(x => x.Products).Include(x => x.ProductCategories).Include(x => x.Pages).Include(x => x.ComponentCategories)
            .Include(x => x.Relations)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSComponentEntry), request.Id);

        var max = await _db.CMSComponentEntries.Where(x => x.ComponentId == s.ComponentId).MaxAsync(x => (int?)x.DisplayOrder, ct) ?? -1;
        var copy = new CMSComponentEntry
        {
            ComponentId = s.ComponentId, CategoryId = s.CategoryId,
            Name = (s.Name + " (copy)").Length > 300 ? s.Name : s.Name + " (copy)",
            Alias = s.Alias, H1Tag = s.H1Tag, SummaryHeading = s.SummaryHeading, BodyHeading = s.BodyHeading,
            Slug = null, Subtitle = s.Subtitle, Date = s.Date, Date2 = s.Date2, VideoUrl = s.VideoUrl,
            ImageMediaId = s.ImageMediaId, ImageAlt = s.ImageAlt, Image2MediaId = s.Image2MediaId, Image2Alt = s.Image2Alt,
            Url = s.Url, UrlLabel = s.UrlLabel, UrlTarget = s.UrlTarget, DocumentMediaId = s.DocumentMediaId,
            Summary = s.Summary, Body = s.Body, Email = s.Email, Phone = s.Phone,
            AltYn = s.AltYn, Alt1 = s.Alt1, Alt2 = s.Alt2, Alt3 = s.Alt3, Alt4 = s.Alt4, Tags = s.Tags,
            IsFeatured = s.IsFeatured, ActiveAtUtc = s.ActiveAtUtc, ExpireAtUtc = s.ExpireAtUtc,
            ParentEntryId = s.ParentEntryId, Address1 = s.Address1, Address2 = s.Address2, City = s.City, State = s.State, Zip = s.Zip,
            Latitude = s.Latitude, Longitude = s.Longitude, HoursJson = s.HoursJson, ExtraJson = s.ExtraJson,
            DisplayOrder = max + 1, IsActive = false,
        };
        foreach (var p in s.Products) copy.Products.Add(new CMSComponentEntryProduct { ProductId = p.ProductId, DisplayOrder = p.DisplayOrder });
        foreach (var c in s.ProductCategories) copy.ProductCategories.Add(new CMSComponentEntryCategory { CategoryId = c.CategoryId });
        foreach (var c in s.ComponentCategories) copy.ComponentCategories.Add(new CMSComponentEntryComponentCategory { CategoryId = c.CategoryId, SortInEntry = c.SortInEntry, SortInCategory = c.SortInCategory });
        foreach (var x in s.Relations) copy.Relations.Add(new CMSComponentEntryRelation { RelatedEntryId = x.RelatedEntryId, DisplayOrder = x.DisplayOrder });
        foreach (var p in s.Pages) copy.Pages.Add(new CMSComponentEntryPage { PageId = p.PageId, DisplayOrder = p.DisplayOrder });

        _db.CMSComponentEntries.Add(copy);
        await _db.SaveChangesAsync(ct);
        return await new GetCmsComponentEntryQueryHandler(_db).Handle(new GetCmsComponentEntryQuery(copy.Id), ct);
    }
}

