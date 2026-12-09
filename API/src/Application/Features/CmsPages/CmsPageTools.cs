using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsWidgets;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

// =====================================================================================================
// Page attributes (PHP echo/pages-attributes): one global configuration for all pages.
// =====================================================================================================

public class CmsPageSlotDto
{
    public string Key { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

/// <summary>The attribute configuration plus the slot catalog the admin form is built from.</summary>
public class CmsPageAttributeSettingsDto : CmsPageAttributeConfigDto
{
    public List<CmsPageSlotDto> Catalog { get; set; } = new();
}

public record GetCmsPageAttributesQuery : IRequest<CmsPageAttributeSettingsDto>;

public class GetCmsPageAttributesQueryHandler : IRequestHandler<GetCmsPageAttributesQuery, CmsPageAttributeSettingsDto>
{
    private readonly ISettingsService _settings;
    public GetCmsPageAttributesQueryHandler(ISettingsService settings) => _settings = settings;

    public async Task<CmsPageAttributeSettingsDto> Handle(GetCmsPageAttributesQuery request, CancellationToken ct)
        => With(await CmsPageAttributeConfig.LoadAsync(_settings, ct));

    internal static CmsPageAttributeSettingsDto With(CmsPageAttributeConfigDto c) => new()
    {
        HasAttributes = c.HasAttributes,
        HasTabs = c.HasTabs,
        Fields = c.Fields,
        Catalog = CmsExtraFields.PageCatalog.Select(s => new CmsPageSlotDto { Key = s.Key, Type = s.Type, Label = s.Label }).ToList(),
    };
}

public record SaveCmsPageAttributesCommand(bool HasAttributes, bool HasTabs, List<CmsExtraFieldDto>? Fields) : IRequest<CmsPageAttributeSettingsDto>;

public class SaveCmsPageAttributesCommandValidator : AbstractValidator<SaveCmsPageAttributesCommand>
{
    public SaveCmsPageAttributesCommandValidator()
    {
        RuleForEach(x => x.Fields).ChildRules(f =>
        {
            f.RuleFor(x => x.Label).MaximumLength(200);
            f.RuleFor(x => x.Help).MaximumLength(1000);
            f.RuleFor(x => x.Options).MaximumLength(4000);
        });
    }
}

public class SaveCmsPageAttributesCommandHandler : IRequestHandler<SaveCmsPageAttributesCommand, CmsPageAttributeSettingsDto>
{
    private readonly ISettingsService _settings;
    public SaveCmsPageAttributesCommandHandler(ISettingsService settings) => _settings = settings;

    public async Task<CmsPageAttributeSettingsDto> Handle(SaveCmsPageAttributesCommand request, CancellationToken ct)
    {
        var config = new CmsPageAttributeConfigDto { HasAttributes = request.HasAttributes, HasTabs = request.HasTabs, Fields = request.Fields ?? new() };
        var json = CmsPageAttributeConfig.Serialize(config);
        await _settings.SetAsync(CmsPageAttributeConfig.SettingKey, json, ct);
        return GetCmsPageAttributesQueryHandler.With(CmsPageAttributeConfig.Parse(json));
    }
}

// =====================================================================================================
// Duplicate (PHP echo/pages/duplicate): new name, URL, parent and status; everything else is copied.
// =====================================================================================================

public record DuplicateCmsPageCommand(Guid Id, string Title, string? Slug = null, Guid? ParentId = null,
    CmsContentStatus Status = CmsContentStatus.Draft) : IRequest<CmsPageDto>;

public class DuplicateCmsPageCommandValidator : AbstractValidator<DuplicateCmsPageCommand>
{
    public DuplicateCmsPageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Slug).MaximumLength(300);
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class DuplicateCmsPageCommandHandler : IRequestHandler<DuplicateCmsPageCommand, CmsPageDto>
{
    private readonly IApplicationDbContext _db;
    public DuplicateCmsPageCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsPageDto> Handle(DuplicateCmsPageCommand request, CancellationToken ct)
    {
        var src = await _db.CMSPages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSPage), request.Id);

        var slug = SlugGenerator.Generate(string.IsNullOrWhiteSpace(request.Slug) ? request.Title : request.Slug);
        if (await _db.CMSPages.AnyAsync(p => p.Slug == slug, ct))
            throw new ConflictException($"A CMS page with slug '{slug}' already exists.");
        await CmsPageRules.ValidateParentAsync(_db, null, request.ParentId, null, ct);

        var last = await _db.CMSPages.Where(p => p.ParentId == request.ParentId).Select(p => (int?)p.DisplayOrder).MaxAsync(ct);
        var copy = new CMSPage
        {
            Title = request.Title.Trim(),
            Slug = slug,
            Status = request.Status,
            ParentId = request.ParentId,
            DisplayOrder = last is int n ? n + 1 : 0,
            PageGroupId = src.PageGroupId,
            ShowInTopBar = src.ShowInTopBar,
            ShowInFooter = src.ShowInFooter,
            MenuText = null,
            DisplayInSitemap = src.DisplayInSitemap,
            ActiveAtUtc = src.ActiveAtUtc,
            ExpireAtUtc = src.ExpireAtUtc,
            CanEdit = src.CanEdit,
            CanDelete = true,
            CanEditUrl = true,
            CanStyle = src.CanStyle,
            CanScript = src.CanScript,
            CanHaveSubpages = src.CanHaveSubpages,
            IsSystemPage = false,
        };
        var content = CmsPageContent.From(src);
        content.Title = copy.Title;
        content.ApplyTo(copy, canStyle: true, canScript: true);
        copy.Body = src.Body;
        _db.CMSPages.Add(copy);

        // SEO travels with the page (PHP kept the meta columns), except the canonical URL.
        var seo = await _db.SeoMetadata.AsNoTracking()
            .FirstOrDefaultAsync(s => s.EntityType == SeoEntityType.CmsPage && s.EntityId == src.Id, ct);
        if (seo is not null)
        {
            _db.SeoMetadata.Add(new SeoMetadata
            {
                EntityType = SeoEntityType.CmsPage,
                EntityId = copy.Id,
                MetaTitle = seo.MetaTitle,
                MetaDescription = seo.MetaDescription,
                MetaKeywords = seo.MetaKeywords,
                H1 = seo.H1,
                MetaImageMediaId = seo.MetaImageMediaId,
                MetaOpenGraph = seo.MetaOpenGraph,
                MetaCustomTags = seo.MetaCustomTags,
                MetaFooterTags = seo.MetaFooterTags,
                NoIndex = seo.NoIndex,
            });
        }

        await _db.SaveChangesAsync(ct);
        var saved = await _db.CMSPages.AsNoTracking().WithDetails().FirstAsync(p => p.Id == copy.Id, ct);
        return CmsPageDto.From(saved);
    }
}

// =====================================================================================================
// Sort (PHP save_sort/content_pages): the order of the pages under one parent.
// =====================================================================================================

public record ReorderCmsPagesCommand(Guid? ParentId, List<Guid> Ids) : IRequest;

public class ReorderCmsPagesCommandHandler : IRequestHandler<ReorderCmsPagesCommand>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsPagesCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ReorderCmsPagesCommand request, CancellationToken ct)
    {
        var ids = (request.Ids ?? new()).Distinct().ToList();
        var pages = await _db.CMSPages.Where(p => p.ParentId == request.ParentId && ids.Contains(p.Id)).ToListAsync(ct);
        for (var i = 0; i < ids.Count; i++)
        {
            var p = pages.FirstOrDefault(x => x.Id == ids[i]);
            if (p is not null) p.DisplayOrder = i;
        }
        await _db.SaveChangesAsync(ct);
    }
}

// =====================================================================================================
// Drafts (PHP content_pages_drafts, enableDrafts=1 on the HK site).
// =====================================================================================================

public class CmsPageDraftDto
{
    public Guid Id { get; set; }
    public Guid PageId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>"draft" or "restore".</summary>
    public string DraftType { get; set; } = "draft";
    public DateTime CreatedOnUtc { get; set; }
    public string? CreatedByName { get; set; }
    public CmsPageContent Content { get; set; } = new();

    public static CmsPageDraftDto From(CMSPageDraft d) => new()
    {
        Id = d.Id,
        PageId = d.PageId,
        Name = d.Name,
        DraftType = d.DraftType,
        CreatedOnUtc = d.CreatedOnUtc,
        CreatedByName = d.CreatedByName,
        Content = CmsPageContent.Parse(d.ContentJson),
    };
}

public static class CmsPageDraftTypes
{
    public const string Draft = "draft", Restore = "restore";
}

public record ListCmsPageDraftsQuery(Guid PageId) : IRequest<List<CmsPageDraftDto>>;

public class ListCmsPageDraftsQueryHandler : IRequestHandler<ListCmsPageDraftsQuery, List<CmsPageDraftDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsPageDraftsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CmsPageDraftDto>> Handle(ListCmsPageDraftsQuery request, CancellationToken ct)
    {
        var drafts = await _db.CMSPageDrafts.AsNoTracking().Where(d => d.PageId == request.PageId)
            .OrderByDescending(d => d.CreatedOnUtc).ToListAsync(ct);
        return drafts.Select(CmsPageDraftDto.From).ToList();
    }
}

/// <summary>Saves a draft or a restore point. Content null = a copy of the live page content.</summary>
public record SaveCmsPageDraftCommand(Guid PageId, string? Name = null, string DraftType = CmsPageDraftTypes.Draft,
    CmsPageContent? Content = null) : IRequest<CmsPageDraftDto>;

public class SaveCmsPageDraftCommandValidator : AbstractValidator<SaveCmsPageDraftCommand>
{
    public SaveCmsPageDraftCommandValidator()
    {
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.Name).MaximumLength(300);
        RuleFor(x => x.DraftType).Must(t => t is CmsPageDraftTypes.Draft or CmsPageDraftTypes.Restore).WithMessage("Draft type must be draft or restore.");
    }
}

public class SaveCmsPageDraftCommandHandler : IRequestHandler<SaveCmsPageDraftCommand, CmsPageDraftDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public SaveCmsPageDraftCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<CmsPageDraftDto> Handle(SaveCmsPageDraftCommand request, CancellationToken ct)
    {
        var page = await _db.CMSPages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.PageId, ct)
            ?? throw new NotFoundException(nameof(CMSPage), request.PageId);

        var content = request.Content ?? CmsPageContent.From(page);
        // Normalise through a scratch page so a draft holds exactly what publishing would write.
        var scratch = new CMSPage { Title = page.Title, Template = page.Template, Styles = page.Styles, Scripts = page.Scripts };
        content.ApplyTo(scratch, canStyle: true, canScript: true);
        var normalised = CmsPageContent.From(scratch);
        normalised.Body = content.Body;

        var draft = new CMSPageDraft
        {
            PageId = page.Id,
            Name = string.IsNullOrWhiteSpace(request.Name) ? scratch.Title : request.Name.Trim(),
            DraftType = request.DraftType,
            ContentJson = normalised.ToJson(),
            CreatedByName = _user.Email,
        };
        _db.CMSPageDrafts.Add(draft);
        await _db.SaveChangesAsync(ct);
        return CmsPageDraftDto.From(draft);
    }
}

/// <summary>Publishes a draft onto the page (PHP Drafts::publishDraft): the live content is saved as a restore
/// point first, then replaced. Settings (URL, parent, status, dates) are not touched.</summary>
public record PublishCmsPageDraftCommand(Guid PageId, Guid DraftId) : IRequest<CmsPageDto>;

public class PublishCmsPageDraftCommandHandler : IRequestHandler<PublishCmsPageDraftCommand, CmsPageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public PublishCmsPageDraftCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<CmsPageDto> Handle(PublishCmsPageDraftCommand request, CancellationToken ct)
    {
        var page = await _db.CMSPages.FirstOrDefaultAsync(p => p.Id == request.PageId, ct)
            ?? throw new NotFoundException(nameof(CMSPage), request.PageId);
        var draft = await _db.CMSPageDrafts.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.DraftId && d.PageId == page.Id, ct)
            ?? throw new NotFoundException(nameof(CMSPageDraft), request.DraftId);

        var isSuper = CmsPageRules.IsSuperAdmin(_user);
        if (!page.CanEdit && !isSuper)
            throw new ForbiddenAccessException("This page is locked and can't be edited.");

        _db.CMSPageDrafts.Add(new CMSPageDraft
        {
            PageId = page.Id,
            Name = $"{page.Title} (before publishing “{draft.Name}”)",
            DraftType = CmsPageDraftTypes.Restore,
            ContentJson = CmsPageContent.From(page).ToJson(),
            CreatedByName = _user.Email,
        });

        var content = CmsPageContent.Parse(draft.ContentJson);
        // Media deleted since the draft was saved would break the image FKs.
        var mediaIds = new[] { content.ImageMediaId, content.Image2MediaId }.OfType<Guid>().ToList();
        var existing = await _db.Media.Where(m => mediaIds.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);
        if (content.ImageMediaId is Guid a && !existing.Contains(a)) content.ImageMediaId = null;
        if (content.Image2MediaId is Guid b && !existing.Contains(b)) content.Image2MediaId = null;

        content.ApplyTo(page, canStyle: isSuper || page.CanStyle, canScript: isSuper || page.CanScript);
        page.Body = string.IsNullOrWhiteSpace(content.Body) ? null : content.Body;
        await _db.SaveChangesAsync(ct);

        var saved = await _db.CMSPages.AsNoTracking().WithDetails().FirstAsync(p => p.Id == page.Id, ct);
        var dto = CmsPageDto.From(saved);
        await CmsPageDto.FillUploadsAsync(_db, new[] { dto }, ct);
        return dto;
    }
}

/// <summary>Edits a saved draft (PHP drafts/edit): its name and content. The live page is not touched.</summary>
public record UpdateCmsPageDraftCommand(Guid PageId, Guid DraftId, string? Name, CmsPageContent Content) : IRequest<CmsPageDraftDto>;

public class UpdateCmsPageDraftCommandValidator : AbstractValidator<UpdateCmsPageDraftCommand>
{
    public UpdateCmsPageDraftCommandValidator()
    {
        RuleFor(x => x.Name).MaximumLength(300);
        RuleFor(x => x.Content).NotNull();
    }
}

public class UpdateCmsPageDraftCommandHandler : IRequestHandler<UpdateCmsPageDraftCommand, CmsPageDraftDto>
{
    private readonly IApplicationDbContext _db;
    public UpdateCmsPageDraftCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsPageDraftDto> Handle(UpdateCmsPageDraftCommand request, CancellationToken ct)
    {
        var draft = await _db.CMSPageDrafts.Include(d => d.Page).FirstOrDefaultAsync(d => d.Id == request.DraftId && d.PageId == request.PageId, ct)
            ?? throw new NotFoundException(nameof(CMSPageDraft), request.DraftId);

        var scratch = new CMSPage { Title = draft.Page?.Title ?? string.Empty, Template = draft.Page?.Template ?? CmsPageRules.DefaultTemplate };
        request.Content.ApplyTo(scratch, canStyle: true, canScript: true);
        var normalised = CmsPageContent.From(scratch);
        normalised.Body = request.Content.Body;

        if (!string.IsNullOrWhiteSpace(request.Name)) draft.Name = request.Name.Trim();
        draft.ContentJson = normalised.ToJson();
        await _db.SaveChangesAsync(ct);
        return CmsPageDraftDto.From(draft);
    }
}

public record DeleteCmsPageDraftCommand(Guid PageId, Guid DraftId) : IRequest;

public class DeleteCmsPageDraftCommandHandler : IRequestHandler<DeleteCmsPageDraftCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsPageDraftCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsPageDraftCommand request, CancellationToken ct)
    {
        var draft = await _db.CMSPageDrafts.FirstOrDefaultAsync(d => d.Id == request.DraftId && d.PageId == request.PageId, ct);
        if (draft is null) return;
        _db.CMSPageDrafts.Remove(draft);
        await _db.SaveChangesAsync(ct);
    }
}

// =====================================================================================================
// Page widgets (PHP Pages → Widgets tab: add widget, per-page heading/class/summary, sort, delete).
// =====================================================================================================

public class CmsPageWidgetDto
{
    /// <summary>The placement id.</summary>
    public Guid Id { get; set; }
    public Guid WidgetId { get; set; }
    public string WidgetName { get; set; } = string.Empty;
    public string? ComponentName { get; set; }
    public Guid? ComponentId { get; set; }
    public bool WidgetIsActive { get; set; }
    public string Location { get; set; } = CmsWidgetLocations.AfterContent;
    public string? Heading { get; set; }
    public string? Summary { get; set; }
    public string? CssClass { get; set; }
    public string? Body { get; set; }
    public Guid? ImageMediaId { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageAlt { get; set; }
    public Guid? Image2MediaId { get; set; }
    public string? Image2Url { get; set; }
    public string? Image2Alt { get; set; }
    public Guid? CategoryId { get; set; }
    public string? WidgetTemplate { get; set; }
    public int DisplayOrder { get; set; }
}

public record ListCmsPageWidgetsQuery(Guid PageId) : IRequest<List<CmsPageWidgetDto>>;

public class ListCmsPageWidgetsQueryHandler : IRequestHandler<ListCmsPageWidgetsQuery, List<CmsPageWidgetDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsPageWidgetsQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<List<CmsPageWidgetDto>> Handle(ListCmsPageWidgetsQuery request, CancellationToken ct)
        => CmsPageWidgets.ListAsync(_db, request.PageId, ct);
}

internal static class CmsPageWidgets
{
    public static Task<List<CmsPageWidgetDto>> ListAsync(IApplicationDbContext db, Guid pageId, CancellationToken ct)
        => db.CMSWidgetPages.AsNoTracking()
            .Where(wp => wp.PageId == pageId && wp.Widget != null && !wp.Widget.Deleted)
            .OrderBy(wp => wp.DisplayOrder).ThenBy(wp => wp.Widget!.Name)
            .Select(wp => new CmsPageWidgetDto
            {
                Id = wp.Id,
                WidgetId = wp.WidgetId,
                WidgetName = wp.Widget!.Name,
                ComponentName = wp.Widget.Component != null ? wp.Widget.Component.Name : null,
                ComponentId = wp.Widget.ComponentId,
                WidgetTemplate = wp.Widget.Template,
                WidgetIsActive = wp.Widget.IsActive,
                Location = wp.Location,
                Heading = wp.Heading,
                Summary = wp.Summary,
                CssClass = wp.CssClass,
                Body = wp.Body,
                ImageMediaId = wp.ImageMediaId,
                ImageUrl = wp.ImageMedia != null ? wp.ImageMedia.Url : null,
                ImageAlt = wp.ImageAlt,
                Image2MediaId = wp.Image2MediaId,
                Image2Url = wp.Image2Media != null ? wp.Image2Media.Url : null,
                Image2Alt = wp.Image2Alt,
                CategoryId = wp.CategoryId,
                DisplayOrder = wp.DisplayOrder,
            })
            .ToListAsync(ct);

    public static void RulesFor<T>(AbstractValidator<T> v, System.Linq.Expressions.Expression<Func<T, string?>> location,
        System.Linq.Expressions.Expression<Func<T, string?>> heading)
    {
        v.RuleFor(location).Must(l => string.IsNullOrWhiteSpace(l) || CmsWidgetLocations.All.Contains(l)).WithMessage("Unknown widget location.");
        v.RuleFor(heading).MaximumLength(300);
    }
}

public record AddCmsPageWidgetCommand(Guid PageId, Guid WidgetId, string? Location = null, string? Heading = null) : IRequest<List<CmsPageWidgetDto>>;

public class AddCmsPageWidgetCommandValidator : AbstractValidator<AddCmsPageWidgetCommand>
{
    public AddCmsPageWidgetCommandValidator()
    {
        RuleFor(x => x.WidgetId).NotEmpty();
        CmsPageWidgets.RulesFor(this, x => x.Location, x => x.Heading);
    }
}

public class AddCmsPageWidgetCommandHandler : IRequestHandler<AddCmsPageWidgetCommand, List<CmsPageWidgetDto>>
{
    private readonly IApplicationDbContext _db;
    public AddCmsPageWidgetCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CmsPageWidgetDto>> Handle(AddCmsPageWidgetCommand request, CancellationToken ct)
    {
        if (!await _db.CMSPages.AnyAsync(p => p.Id == request.PageId, ct))
            throw new NotFoundException(nameof(CMSPage), request.PageId);
        if (!await _db.CMSWidgets.AnyAsync(w => w.Id == request.WidgetId, ct))
            throw new NotFoundException(nameof(CMSWidget), request.WidgetId);

        var last = await _db.CMSWidgetPages.Where(wp => wp.PageId == request.PageId).Select(wp => (int?)wp.DisplayOrder).MaxAsync(ct);
        _db.CMSWidgetPages.Add(new CMSWidgetPage
        {
            PageId = request.PageId,
            WidgetId = request.WidgetId,
            Location = string.IsNullOrWhiteSpace(request.Location) ? CmsWidgetLocations.AfterContent : request.Location,
            Heading = string.IsNullOrWhiteSpace(request.Heading) ? null : request.Heading.Trim(),
            DisplayOrder = last is int n ? n + 1 : 0,
        });
        await _db.SaveChangesAsync(ct);
        return await CmsPageWidgets.ListAsync(_db, request.PageId, ct);
    }
}

public record UpdateCmsPageWidgetCommand(Guid PageId, Guid PlacementId, string? Location = null, string? Heading = null,
    string? Summary = null, string? CssClass = null,
    string? Body = null, Guid? ImageMediaId = null, string? ImageAlt = null,
    Guid? Image2MediaId = null, string? Image2Alt = null, Guid? CategoryId = null) : IRequest<List<CmsPageWidgetDto>>;

public class UpdateCmsPageWidgetCommandValidator : AbstractValidator<UpdateCmsPageWidgetCommand>
{
    public UpdateCmsPageWidgetCommandValidator()
    {
        CmsPageWidgets.RulesFor(this, x => x.Location, x => x.Heading);
        RuleFor(x => x.CssClass).MaximumLength(200);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
    }
}

public class UpdateCmsPageWidgetCommandHandler : IRequestHandler<UpdateCmsPageWidgetCommand, List<CmsPageWidgetDto>>
{
    private readonly IApplicationDbContext _db;
    public UpdateCmsPageWidgetCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CmsPageWidgetDto>> Handle(UpdateCmsPageWidgetCommand request, CancellationToken ct)
    {
        var wp = await _db.CMSWidgetPages.FirstOrDefaultAsync(x => x.Id == request.PlacementId && x.PageId == request.PageId, ct)
            ?? throw new NotFoundException(nameof(CMSWidgetPage), request.PlacementId);
        wp.Location = string.IsNullOrWhiteSpace(request.Location) ? CmsWidgetLocations.AfterContent : request.Location;
        wp.Heading = string.IsNullOrWhiteSpace(request.Heading) ? null : request.Heading.Trim();
        wp.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary;
        wp.CssClass = string.IsNullOrWhiteSpace(request.CssClass) ? null : request.CssClass.Trim();
        wp.Body = string.IsNullOrWhiteSpace(request.Body) ? null : request.Body;
        wp.ImageAlt = string.IsNullOrWhiteSpace(request.ImageAlt) ? null : request.ImageAlt.Trim();
        wp.Image2Alt = string.IsNullOrWhiteSpace(request.Image2Alt) ? null : request.Image2Alt.Trim();

        var mediaIds = new[] { request.ImageMediaId, request.Image2MediaId }.OfType<Guid>().ToList();
        var knownMedia = mediaIds.Count == 0
            ? new List<Guid>()
            : await _db.Media.Where(m => mediaIds.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);
        if (mediaIds.Except(knownMedia).Any())
            throw new NotFoundException("Media", mediaIds.Except(knownMedia).First());
        wp.ImageMediaId = request.ImageMediaId;
        wp.Image2MediaId = request.Image2MediaId;

        if (request.CategoryId is Guid categoryId)
        {
            // Only a category of the widget's own component (PHP lists that component's categories).
            var componentId = await _db.CMSWidgets.Where(w => w.Id == wp.WidgetId).Select(w => w.ComponentId).FirstOrDefaultAsync(ct);
            var ok = componentId is not null &&
                     await _db.CMSComponentCategories.AnyAsync(c => c.Id == categoryId && c.ComponentId == componentId, ct);
            if (!ok)
                throw new HKPartsEcommerce.Application.Common.Exceptions.ValidationException(new[] { new FluentValidation.Results.ValidationFailure("CategoryId", "That category doesn't belong to this widget's component.") });
        }
        wp.CategoryId = request.CategoryId;
        await _db.SaveChangesAsync(ct);
        return await CmsPageWidgets.ListAsync(_db, request.PageId, ct);
    }
}

public record DeleteCmsPageWidgetCommand(Guid PageId, Guid PlacementId) : IRequest<List<CmsPageWidgetDto>>;

public class DeleteCmsPageWidgetCommandHandler : IRequestHandler<DeleteCmsPageWidgetCommand, List<CmsPageWidgetDto>>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsPageWidgetCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CmsPageWidgetDto>> Handle(DeleteCmsPageWidgetCommand request, CancellationToken ct)
    {
        var wp = await _db.CMSWidgetPages.FirstOrDefaultAsync(x => x.Id == request.PlacementId && x.PageId == request.PageId, ct);
        if (wp is not null)
        {
            _db.CMSWidgetPages.Remove(wp);
            await _db.SaveChangesAsync(ct);
        }
        return await CmsPageWidgets.ListAsync(_db, request.PageId, ct);
    }
}

public record ReorderCmsPageWidgetsCommand(Guid PageId, List<Guid> Ids) : IRequest<List<CmsPageWidgetDto>>;

public class ReorderCmsPageWidgetsCommandHandler : IRequestHandler<ReorderCmsPageWidgetsCommand, List<CmsPageWidgetDto>>
{
    private readonly IApplicationDbContext _db;
    public ReorderCmsPageWidgetsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CmsPageWidgetDto>> Handle(ReorderCmsPageWidgetsCommand request, CancellationToken ct)
    {
        var ids = (request.Ids ?? new()).Distinct().ToList();
        var rows = await _db.CMSWidgetPages.Where(x => x.PageId == request.PageId && ids.Contains(x.Id)).ToListAsync(ct);
        for (var i = 0; i < ids.Count; i++)
        {
            var r = rows.FirstOrDefault(x => x.Id == ids[i]);
            if (r is not null) r.DisplayOrder = i;
        }
        await _db.SaveChangesAsync(ct);
        return await CmsPageWidgets.ListAsync(_db, request.PageId, ct);
    }
}
