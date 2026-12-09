using FluentValidation;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>The editable fields shared by create and update (PHP Pages: Settings + Content tabs).</summary>
public interface ICmsPageInput
{
    string Title { get; }
    string? Slug { get; }
    string? Body { get; }
    CmsContentStatus Status { get; }
    Guid? PageGroupId { get; }
    int DisplayOrder { get; }
    bool ShowInTopBar { get; }
    bool ShowInFooter { get; }
    Guid? ParentId { get; }
    string? Template { get; }
    string? CssClass { get; }
    string? MenuText { get; }
    bool DisplayInSitemap { get; }
    string? ShortDescription { get; }
    Guid? ImageMediaId { get; }
    string? ImageAlt { get; }
    Guid? Image2MediaId { get; }
    string? Image2Alt { get; }
    string? Embed { get; }
    string? Styles { get; }
    string? Scripts { get; }
    DateTime? ActiveAtUtc { get; }
    DateTime? ExpireAtUtc { get; }
    bool? CanEdit { get; }
    bool? CanDelete { get; }
    bool? CanEditUrl { get; }
    bool? CanStyle { get; }
    bool? CanScript { get; }
    bool? CanHaveSubpages { get; }
    /// <summary>Null leaves the tabs untouched.</summary>
    List<CmsPageTabDto>? Tabs { get; }
    /// <summary>Null leaves the attribute values untouched.</summary>
    Dictionary<string, string?>? Extra { get; }
}

public static class CmsPageInputRules
{
    public static void Apply<T>(AbstractValidator<T> v) where T : ICmsPageInput
    {
        v.RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        v.RuleFor(x => x.Slug).MaximumLength(300);
        v.RuleFor(x => x.Status).IsInEnum();
        v.RuleFor(x => x.Template).Must(t => string.IsNullOrWhiteSpace(t) || CmsPageRules.Templates.Contains(t))
            .WithMessage("Unknown view template.");
        v.RuleFor(x => x.CssClass).MaximumLength(200);
        v.RuleFor(x => x.MenuText).MaximumLength(300);
        v.RuleFor(x => x.ImageAlt).MaximumLength(300);
        v.RuleFor(x => x.Image2Alt).MaximumLength(300);
        v.RuleFor(x => x.ExpireAtUtc).GreaterThan(x => x.ActiveAtUtc)
            .When(x => x.ActiveAtUtc.HasValue && x.ExpireAtUtc.HasValue)
            .WithMessage("The expiration date must be after the active date.");
        v.RuleFor(x => x.Tabs).Must(t => t is null || t.Count <= CmsPageRules.MaxTabs)
            .WithMessage($"A page can have at most {CmsPageRules.MaxTabs} tabs.");
        v.RuleForEach(x => x.Tabs).ChildRules(t => t.RuleFor(x => x.Label).MaximumLength(200));
    }
}

/// <summary>Writes an <see cref="ICmsPageInput"/> onto a page, applying the PHP "Edreamz only" restrictions.</summary>
public static class CmsPageWriter
{
    public static async Task ApplyAsync(IApplicationDbContext db, CMSPage entity, ICmsPageInput input, bool isSuperAdmin, bool isCreate, CancellationToken ct)
    {
        // URL: locked for everyone but SuperAdmin when "Can Edit URL?" is off.
        if (isCreate || entity.CanEditUrl || isSuperAdmin)
        {
            var slug = SlugGenerator.Generate(string.IsNullOrWhiteSpace(input.Slug) ? input.Title : input.Slug);
            if (await db.CMSPages.AnyAsync(p => p.Slug == slug && p.Id != entity.Id, ct))
                throw new ConflictException($"A CMS page with slug '{slug}' already exists.");
            entity.Slug = slug;
        }

        if (input.PageGroupId is Guid groupId && !await db.CMSPageGroups.AnyAsync(g => g.Id == groupId, ct))
            throw new NotFoundException(nameof(CMSPageGroup), groupId);

        await CmsPageRules.ValidateParentAsync(db, isCreate ? null : entity.Id, input.ParentId, isCreate ? null : entity.ParentId, ct);

        foreach (var mediaId in new[] { input.ImageMediaId, input.Image2MediaId }.OfType<Guid>().Distinct())
            if (!await db.Media.AnyAsync(m => m.Id == mediaId, ct))
                throw new NotFoundException(nameof(Media), mediaId);

        // "Edreamz only" flags: SuperAdmin sets them; for everyone else they keep their value (defaults on create).
        if (isSuperAdmin)
        {
            entity.CanEdit = input.CanEdit ?? entity.CanEdit;
            entity.CanDelete = input.CanDelete ?? entity.CanDelete;
            entity.CanEditUrl = input.CanEditUrl ?? entity.CanEditUrl;
            entity.CanStyle = input.CanStyle ?? entity.CanStyle;
            entity.CanScript = input.CanScript ?? entity.CanScript;
            entity.CanHaveSubpages = input.CanHaveSubpages ?? entity.CanHaveSubpages;
        }

        entity.Title = input.Title.Trim();
        entity.Status = input.Status;
        entity.PageGroupId = input.PageGroupId;
        entity.DisplayOrder = input.DisplayOrder;
        entity.ShowInTopBar = input.ShowInTopBar;
        entity.ShowInFooter = input.ShowInFooter;
        entity.ParentId = input.ParentId;
        entity.MenuText = Clean(input.MenuText);
        entity.DisplayInSitemap = input.DisplayInSitemap;
        entity.ActiveAtUtc = input.ActiveAtUtc;
        entity.ExpireAtUtc = input.ExpireAtUtc;

        var content = new CmsPageContent
        {
            Title = input.Title,
            Template = string.IsNullOrWhiteSpace(input.Template) ? entity.Template : input.Template,
            CssClass = input.CssClass,
            ShortDescription = input.ShortDescription,
            Body = input.Body,
            ImageMediaId = input.ImageMediaId,
            ImageAlt = input.ImageAlt,
            Image2MediaId = input.Image2MediaId,
            Image2Alt = input.Image2Alt,
            Embed = input.Embed,
            Styles = input.Styles,
            Scripts = input.Scripts,
            Tabs = input.Tabs ?? CmsPageRules.ParseTabs(entity.TabsJson),
            Extra = input.Extra ?? CmsExtraFieldsValues(entity),
        };
        // Body kept verbatim (only blank → null) so rich-text whitespace survives, as before.
        content.ApplyTo(entity, canStyle: isSuperAdmin || entity.CanStyle, canScript: isSuperAdmin || entity.CanScript);
        entity.Body = string.IsNullOrWhiteSpace(input.Body) ? null : input.Body;
    }

    private static Dictionary<string, string?> CmsExtraFieldsValues(CMSPage p)
        => CmsComponents.CmsExtraFields.ParseValues(p.ExtraJson);

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
