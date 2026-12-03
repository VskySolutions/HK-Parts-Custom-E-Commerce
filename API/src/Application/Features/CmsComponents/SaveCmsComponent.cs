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
/// Creates (Id null) or updates a component definition — every tab of the PHP "Manage Components" form: Settings
/// (parent, slug, order, icon, name add-on label, has_* switches, hours timezone), Extra Fields, Extra Category Fields,
/// Associations and Security. Alias must be unique. Null lists / settings leave the stored value untouched.
/// </summary>
public record SaveCmsComponentCommand(
    Guid? Id,
    string Name,
    string Alias,
    string? NameLabel = null,
    string? MenuIcon = null,
    List<CmsComponentFieldDto>? Fields = null,
    string OrderBy = "sort",
    bool OrderDescending = false,
    int? DisplayOrder = null,
    bool IsActive = true,
    Guid? ParentId = null,
    string? HoursTimezone = null,
    List<CmsExtraFieldDto>? ExtraFields = null,
    List<CmsExtraFieldDto>? CategoryFields = null,
    List<CmsRelatedComponentDto>? RelatedComponents = null,
    List<Guid>? CategoryRelatedComponents = null,
    int? SortByCategory = null,
    int? SecurityLevel = null,
    string? SecurityType = null,
    string? SecurityCheckName = null,
    string? SecurityCheckValue = null,
    string? SecurityDeniedMessage = null) : IRequest<CmsComponentDto>;

public class SaveCmsComponentCommandValidator : AbstractValidator<SaveCmsComponentCommand>
{
    public SaveCmsComponentCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Alias).NotEmpty().MaximumLength(150)
            .Matches("^[a-z0-9][a-z0-9-_]*$").WithMessage("Alias may contain only lower-case letters, numbers, '-' and '_'.");
        RuleFor(x => x.NameLabel).MaximumLength(200);
        RuleFor(x => x.MenuIcon).MaximumLength(100);
        RuleFor(x => x.OrderBy).Must(o => CmsComponentFields.OrderByOptions.Contains(o))
            .WithMessage("Order by must be one of: " + string.Join(", ", CmsComponentFields.OrderByOptions));
        RuleFor(x => x.HoursTimezone).MaximumLength(64);
        RuleFor(x => x.SortByCategory).InclusiveBetween(0, 2).When(x => x.SortByCategory.HasValue);
        RuleFor(x => x.SecurityLevel).InclusiveBetween(0, 2).When(x => x.SecurityLevel.HasValue);
        RuleFor(x => x.SecurityType).Must(t => t is null or "cookie" or "session").WithMessage("Security check type must be cookie or session.");
        RuleFor(x => x.SecurityCheckName).MaximumLength(200)
            .NotEmpty().When(x => x.SecurityLevel > 0).WithMessage("Enter the variable name to check when security is on.");
        RuleFor(x => x.SecurityCheckValue).MaximumLength(500);
        RuleFor(x => x).Must(x => x.Id is null || x.ParentId != x.Id).WithMessage("A component can't be its own parent.");
    }
}

public class SaveCmsComponentCommandHandler : IRequestHandler<SaveCmsComponentCommand, CmsComponentDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsComponentCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentDto> Handle(SaveCmsComponentCommand r, CancellationToken ct)
    {
        var alias = r.Alias.Trim().ToLowerInvariant();
        if (await _db.CMSComponents.AnyAsync(c => c.Alias == alias && c.Id != r.Id, ct))
            throw new ConflictException($"A component with alias '{alias}' already exists.");

        if (r.ParentId is { } parentId)
        {
            // Walk up from the chosen parent: it must exist and must not be this component or one of its children.
            var cursor = (Guid?)parentId;
            for (var depth = 0; cursor is { } cid && depth < 20; depth++)
            {
                if (cid == r.Id) throw new ConflictException("The parent can't be this component or one of its sub-components.");
                var row = await _db.CMSComponents.AsNoTracking().Where(c => c.Id == cid).Select(c => new { c.ParentId }).FirstOrDefaultAsync(ct)
                    ?? throw new NotFoundException(nameof(CMSComponent), cid);
                cursor = row.ParentId;
            }
        }

        CMSComponent e;
        if (r.Id is { } id)
        {
            e = await _db.CMSComponents.FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException(nameof(CMSComponent), id);
        }
        else
        {
            var max = await _db.CMSComponents.MaxAsync(c => (int?)c.DisplayOrder, ct) ?? -1;
            e = new CMSComponent { DisplayOrder = max + 1 };
            _db.CMSComponents.Add(e);
        }

        e.Name = r.Name.Trim();
        e.Alias = alias;
        e.NameLabel = string.IsNullOrWhiteSpace(r.NameLabel) ? null : r.NameLabel.Trim();
        e.MenuIcon = string.IsNullOrWhiteSpace(r.MenuIcon) ? null : r.MenuIcon.Trim();
        if (r.Fields is not null) e.FieldsJson = CmsComponentFields.Serialize(r.Fields);
        e.OrderBy = r.OrderBy;
        e.OrderDescending = r.OrderDescending;
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;
        e.ParentId = r.ParentId;
        e.HoursTimezone = string.IsNullOrWhiteSpace(r.HoursTimezone) ? null : r.HoursTimezone.Trim();

        if (r.ExtraFields is not null) e.ExtraFieldsJson = CmsExtraFields.Serialize(r.ExtraFields, CmsExtraFields.EntryCatalog);
        if (r.CategoryFields is not null) e.CategoryFieldsJson = CmsExtraFields.Serialize(r.CategoryFields, CmsExtraFields.CategoryCatalog);

        if (r.RelatedComponents is not null)
        {
            var wanted = r.RelatedComponents.Where(x => x.ComponentId != e.Id).GroupBy(x => x.ComponentId).Select(g => g.First()).ToList();
            var ids = wanted.Select(x => x.ComponentId).ToList();
            var valid = await _db.CMSComponents.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
            e.RelatedComponentsJson = JsonSerializer.Serialize(wanted.Where(x => valid.Contains(x.ComponentId)).ToList(), CmsExtraFields.Json);
        }
        if (r.CategoryRelatedComponents is not null)
        {
            var ids = r.CategoryRelatedComponents.Where(x => x != e.Id).Distinct().ToList();
            var valid = await _db.CMSComponents.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
            e.CategoryRelatedComponentsJson = JsonSerializer.Serialize(ids.Where(valid.Contains).ToList(), CmsExtraFields.Json);
        }
        if (r.SortByCategory.HasValue) e.SortByCategory = r.SortByCategory.Value;

        if (r.SecurityLevel.HasValue)
        {
            e.SecurityLevel = r.SecurityLevel.Value;
            e.SecurityType = r.SecurityType ?? "cookie";
            e.SecurityCheckName = string.IsNullOrWhiteSpace(r.SecurityCheckName) ? null : r.SecurityCheckName.Trim();
            e.SecurityCheckValue = string.IsNullOrEmpty(r.SecurityCheckValue) ? null : r.SecurityCheckValue;
            e.SecurityDeniedMessage = string.IsNullOrWhiteSpace(r.SecurityDeniedMessage) ? null : r.SecurityDeniedMessage.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return await new GetCmsComponentQueryHandler(_db).Handle(new GetCmsComponentQuery(e.Id), ct);
    }
}
