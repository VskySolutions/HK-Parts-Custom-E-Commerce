using System.Globalization;
using System.Text;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

// Entry list tools from the PHP component listing: comment counts, multi-select "Set Action" and Export.

internal static class CommentCounts
{
    /// <summary>Fills CommentCount / PendingCommentCount on admin entry rows (one grouped query).</summary>
    public static async Task FillAsync(IApplicationDbContext db, IEnumerable<CmsComponentEntryDto> rows, CancellationToken ct)
    {
        var list = rows.ToList();
        if (list.Count == 0) return;
        var ids = list.Select(r => r.Id).ToList();
        var counts = await db.CMSComponentComments.AsNoTracking()
            .Where(c => ids.Contains(c.EntryId))
            .GroupBy(c => c.EntryId)
            .Select(g => new { EntryId = g.Key, Total = g.Count(), Pending = g.Count(c => !c.IsApproved) })
            .ToListAsync(ct);
        foreach (var r in list)
        {
            var c = counts.FirstOrDefault(x => x.EntryId == r.Id);
            r.CommentCount = c?.Total ?? 0;
            r.PendingCommentCount = c?.Pending ?? 0;
        }
    }
}

/// <summary>PHP listing "Select Action…": delete | active | inactive, applied to the ticked entries of one component.</summary>
public record BulkCmsComponentEntriesCommand(Guid ComponentId, List<Guid> Ids, string Action) : IRequest<int>;

public class BulkCmsComponentEntriesCommandValidator : AbstractValidator<BulkCmsComponentEntriesCommand>
{
    public static readonly string[] Actions = { "delete", "active", "inactive" };

    public BulkCmsComponentEntriesCommandValidator()
    {
        RuleFor(x => x.ComponentId).NotEmpty();
        RuleFor(x => x.Ids).NotEmpty().WithMessage("Select at least one entry.");
        RuleFor(x => x.Action).Must(a => Actions.Contains((a ?? string.Empty).ToLowerInvariant()))
            .WithMessage("Action must be delete, active or inactive.");
    }
}

public class BulkCmsComponentEntriesCommandHandler : IRequestHandler<BulkCmsComponentEntriesCommand, int>
{
    private readonly IApplicationDbContext _db;
    public BulkCmsComponentEntriesCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(BulkCmsComponentEntriesCommand r, CancellationToken ct)
    {
        var ids = r.Ids.Distinct().ToList();
        var entries = await _db.CMSComponentEntries.Where(e => e.ComponentId == r.ComponentId && ids.Contains(e.Id)).ToListAsync(ct);
        switch (r.Action.ToLowerInvariant())
        {
            case "delete": _db.CMSComponentEntries.RemoveRange(entries); break;
            case "active": foreach (var e in entries) e.IsActive = true; break;
            case "inactive": foreach (var e in entries) e.IsActive = false; break;
        }
        await _db.SaveChangesAsync(ct);
        return entries.Count;
    }
}

public record CmsExportFieldDto(string Key, string Label);

/// <summary>Columns offered by the Export screen: the fixed entry columns plus the component's enabled fields.</summary>
public record GetCmsComponentExportFieldsQuery(Guid ComponentId) : IRequest<IReadOnlyList<CmsExportFieldDto>>;

public class GetCmsComponentExportFieldsQueryHandler : IRequestHandler<GetCmsComponentExportFieldsQuery, IReadOnlyList<CmsExportFieldDto>>
{
    private readonly IApplicationDbContext _db;
    public GetCmsComponentExportFieldsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CmsExportFieldDto>> Handle(GetCmsComponentExportFieldsQuery r, CancellationToken ct)
    {
        var c = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.ComponentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponent), r.ComponentId);
        return CmsEntryExport.FieldsFor(c);
    }
}

public record ExportCmsComponentEntriesQuery(
    Guid ComponentId,
    List<string> Fields,
    bool FullUrls = false,
    string? StorefrontBaseUrl = null,
    string? MediaBaseUrl = null) : IRequest<CmsExportFileDto>;

public record CmsExportFileDto(byte[] Content, string FileName);

public class ExportCmsComponentEntriesQueryHandler : IRequestHandler<ExportCmsComponentEntriesQuery, CmsExportFileDto>
{
    private readonly IApplicationDbContext _db;
    public ExportCmsComponentEntriesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsExportFileDto> Handle(ExportCmsComponentEntriesQuery r, CancellationToken ct)
    {
        var c = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.ComponentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponent), r.ComponentId);

        var offered = CmsEntryExport.FieldsFor(c);
        var wanted = (r.Fields ?? new()).Select(f => f.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var columns = offered.Where(f => wanted.Contains(f.Key)).ToList();
        if (columns.Count == 0) columns = offered.ToList();

        // PHP orders the export by id; our ids are Guids, so creation order is the equivalent.
        var entries = await _db.CMSComponentEntries.AsNoTracking().WithDetails()
            .Where(e => e.ComponentId == r.ComponentId)
            .OrderBy(e => e.CreatedOnUtc).ThenBy(e => e.DisplayOrder)
            .ToListAsync(ct);

        string? Abs(string? baseUrl, string? path)
        {
            if (!r.FullUrls || string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(baseUrl)) return path;
            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return path;
            return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
        }

        var seo = new Dictionary<Guid, SeoMetadata>();
        if (columns.Any(x => x.Key is "metaTitle" or "metaDescription"))
        {
            var ids = entries.Select(e => e.Id).ToList();
            seo = await _db.SeoMetadata.AsNoTracking()
                .Where(s => s.EntityType == Domain.Enums.SeoEntityType.ComponentEntry && ids.Contains(s.EntityId))
                .ToDictionaryAsync(s => s.EntityId, ct);
        }

        var uploads = columns.Any(x => x.Key.StartsWith("x.upload", StringComparison.Ordinal))
            ? await CmsExtraFields.LoadUploadsAsync(_db, entries.Select(e => (IDictionary<string, string?>)CmsExtraFields.ParseValues(e.ExtraJson)), ct)
            : new Dictionary<Guid, CmsUploadRefDto>();

        var rows = entries.Select(e => columns.Select(col => col.Key switch
        {
            "metaTitle" => seo.TryGetValue(e.Id, out var m1) ? m1.MetaTitle : null,
            "metaDescription" => seo.TryGetValue(e.Id, out var m2) ? m2.MetaDescription : null,
            var k when k.StartsWith("x.upload", StringComparison.Ordinal) =>
                Guid.TryParse(CmsExtraFields.ParseValues(e.ExtraJson).GetValueOrDefault(k[2..]), out var mid) && uploads.TryGetValue(mid, out var up) ? Abs(r.MediaBaseUrl, up.Url) : null,
            _ => CmsEntryExport.Value(e, col.Key, c.Alias, Abs, r.StorefrontBaseUrl, r.MediaBaseUrl),
        }).ToArray());
        var csv = Csv.Write(columns.Select(x => x.Label).ToArray(), rows);
        var name = new string(c.Name.Where(char.IsLetterOrDigit).ToArray());
        return new CmsExportFileDto(Encoding.UTF8.GetBytes(csv),
            $"{(name.Length == 0 ? "components" : name)}_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }
}

internal static class CmsEntryExport
{
    // Always-present entry columns, in the PHP add-entry order.
    private static readonly (string Key, string Label)[] Fixed =
    {
        ("name", "Name"), ("alias", "Alias"), ("h1Tag", "H1 Tag"), ("isActive", "Status"),
        ("activeAt", "Active Date/Time"), ("expireAt", "Expiration Date/Time"), ("displayOrder", "Sort"),
    };

    public static IReadOnlyList<CmsExportFieldDto> FieldsFor(CMSComponent c)
    {
        var list = Fixed.Select(f => new CmsExportFieldDto(f.Key, f.Key == "name" && !string.IsNullOrWhiteSpace(c.NameLabel) ? c.NameLabel! : f.Label)).ToList();
        foreach (var f in CmsComponentFields.Parse(c.FieldsJson).Where(f => f.Enabled))
        {
            switch (f.Key)
            {
                case "seo": list.AddRange(new[] { new CmsExportFieldDto("metaTitle", "Meta Title"), new CmsExportFieldDto("metaDescription", "Meta Description") }); break;
                case "comments": case "hours": case "multiUpload": case "ctgPages": case "ctgCategory": break;
                case "address":
                    list.AddRange(new CmsExportFieldDto[] { new("address1", "Street Address"), new("address2", "Suite/Apt."), new("city", "City"), new("state", "State"), new("zip", "Zip Code") });
                    break;
                case "latLong": list.AddRange(new CmsExportFieldDto[] { new("latitude", "Latitude"), new("longitude", "Longitude") }); break;
                case "url": list.Add(new(f.Key, f.Label)); list.Add(new("urlLabel", f.Label + " Label")); break;
                case "image": list.Add(new(f.Key, f.Label)); list.Add(new("imageAlt", f.Label + " Alt")); break;
                case "image2": list.Add(new(f.Key, f.Label)); list.Add(new("image2Alt", f.Label + " Alt")); break;
                default: list.Add(new(f.Key, f.Label)); break;
            }
        }
        // Extra Fields tab slots (uploads export the file URL).
        foreach (var x in CmsExtraFields.Parse(c.ExtraFieldsJson, CmsExtraFields.EntryCatalog).Where(x => x.Enabled))
            list.Add(new("x." + x.Key, x.Label));
        return list;
    }

    private static string? D(DateTime? d) => d?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string? Value(CMSComponentEntry e, string key, string componentAlias,
        Func<string?, string?, string?> abs, string? storefrontBase, string? mediaBase) => key switch
    {
        "name" => e.Name,
        "alias" => e.Alias,
        "h1Tag" => e.H1Tag,
        "isActive" => e.IsActive ? "Active" : "Inactive",
        "activeAt" => D(e.ActiveAtUtc),
        "expireAt" => D(e.ExpireAtUtc),
        "displayOrder" => e.DisplayOrder.ToString(CultureInfo.InvariantCulture),
        // Only Media entries have a storefront page; other components export the bare slug.
        "slug" => componentAlias == "media" && !string.IsNullOrEmpty(e.Slug) ? abs(storefrontBase, "/shop/media/" + e.Slug) : e.Slug,
        "subtitle" => e.Subtitle,
        "date" => D(e.Date),
        "date2" => D(e.Date2),
        "category" => string.Join(", ", e.ComponentCategories.Where(c => c.Category != null).Select(c => c.Category!.Name)),
        "summaryHeading" => e.SummaryHeading,
        "summary" => e.Summary,
        "bodyHeading" => e.BodyHeading,
        "body" => e.Body,
        "image" => abs(mediaBase, e.ImageMedia?.Url),
        "imageAlt" => e.ImageAlt,
        "image2" => abs(mediaBase, e.Image2Media?.Url),
        "image2Alt" => e.Image2Alt,
        "video" => e.VideoUrl,
        "url" => e.Url,
        "urlLabel" => e.UrlLabel,
        "document" => abs(mediaBase, e.DocumentMedia?.Url),
        "email" => e.Email,
        "phone" => e.Phone,
        "altYn" => e.AltYn ? "Yes" : "No",
        "alt1" => e.Alt1,
        "alt2" => e.Alt2,
        "alt3" => e.Alt3,
        "alt4" => e.Alt4,
        "tags" => e.Tags,
        "featured" => e.IsFeatured ? "Yes" : "No",
        "products" => string.Join(", ", e.Products.Where(p => p.Product != null).OrderBy(p => p.DisplayOrder).Select(p => p.Product!.Sku ?? p.Product.Name)),
        "productCategories" => string.Join(", ", e.ProductCategories.Where(c => c.Category != null).Select(c => c.Category!.Name)),
        "pages" => string.Join(", ", e.Pages.Where(p => p.Page != null).Select(p => p.Page!.Title)),
        "address1" => e.Address1,
        "address2" => e.Address2,
        "city" => e.City,
        "state" => e.State,
        "zip" => e.Zip,
        "latitude" => e.Latitude?.ToString(CultureInfo.InvariantCulture),
        "longitude" => e.Longitude?.ToString(CultureInfo.InvariantCulture),
        _ when key.StartsWith("x.", StringComparison.Ordinal) => CmsExtraFields.ParseValues(e.ExtraJson).GetValueOrDefault(key[2..]),
        _ => null,
    };
}

/// <summary>
/// PHP "Upload Multiple" on the entry list (has_multi_upload): one new active entry per uploaded file, named after the
/// file (extension dropped). Images go in the entry image (alt = name), documents in the entry document. The files are
/// uploaded through the media library first; this links them. Returns the number of entries created.
/// </summary>
public record MultiUploadCmsComponentEntriesCommand(Guid ComponentId, string FileType, List<Guid> MediaIds, Guid? ParentEntryId = null) : IRequest<int>;

public class MultiUploadCmsComponentEntriesCommandValidator : AbstractValidator<MultiUploadCmsComponentEntriesCommand>
{
    public MultiUploadCmsComponentEntriesCommandValidator()
    {
        RuleFor(x => x.FileType).Must(t => t is "images" or "documents").WithMessage("File type must be images or documents.");
        RuleFor(x => x.MediaIds).NotEmpty().Must(m => m.Count <= 200).WithMessage("Upload between 1 and 200 files at a time.");
    }
}

public class MultiUploadCmsComponentEntriesCommandHandler : IRequestHandler<MultiUploadCmsComponentEntriesCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public MultiUploadCmsComponentEntriesCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<int> Handle(MultiUploadCmsComponentEntriesCommand r, CancellationToken ct)
    {
        var component = await _db.CMSComponents.AsNoTracking().FirstOrDefaultAsync(c => c.Id == r.ComponentId, ct)
            ?? throw new NotFoundException(nameof(CMSComponent), r.ComponentId);
        if (!CmsComponentFields.IsOn(component.FieldsJson, "multiUpload"))
            throw new ConflictException($"Multi upload is switched off for \"{component.Name}\".");

        Guid? parentEntryId = null;
        if (component.ParentId is { } parentComponentId)
        {
            if (r.ParentEntryId is not { } pid || !await _db.CMSComponentEntries.AnyAsync(x => x.Id == pid && x.ComponentId == parentComponentId, ct))
                throw new ConflictException("Choose the parent entry these uploads belong to.");
            parentEntryId = pid;
        }

        var ids = r.MediaIds.Distinct().ToList();
        var media = await _db.Media.AsNoTracking().Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.OriginalFileName }).ToListAsync(ct);
        var max = await _db.CMSComponentEntries.Where(x => x.ComponentId == r.ComponentId).MaxAsync(x => (int?)x.DisplayOrder, ct) ?? -1;
        var now = _clock.UtcNow;

        var count = 0;
        foreach (var id in ids)
        {
            var m = media.FirstOrDefault(x => x.Id == id);
            if (m is null) continue;
            var name = Path.GetFileNameWithoutExtension(m.OriginalFileName);
            if (string.IsNullOrWhiteSpace(name)) name = m.OriginalFileName;
            if (name.Length > 300) name = name[..300];
            var entry = new CMSComponentEntry
            {
                ComponentId = r.ComponentId,
                ParentEntryId = parentEntryId,
                Name = name,
                Alias = CmsComponentFields.ToAlias(name),
                ActiveAtUtc = now,
                IsActive = true,
                DisplayOrder = ++max,
            };
            if (r.FileType == "documents") entry.DocumentMediaId = m.Id;
            else { entry.ImageMediaId = m.Id; entry.ImageAlt = name; }
            _db.CMSComponentEntries.Add(entry);
            count++;
        }

        await _db.SaveChangesAsync(ct);
        return count;
    }
}
