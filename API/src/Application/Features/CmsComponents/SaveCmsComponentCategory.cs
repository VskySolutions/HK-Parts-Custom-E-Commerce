using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record SaveCmsComponentCategoryCommand(
    Guid? Id,
    Guid ComponentId,
    string Name,
    string? Slug = null,
    string? Summary = null,
    int? DisplayOrder = null,
    bool IsActive = true,
    Dictionary<string, string?>? Extra = null,
    // PHP category form: Details, Custom Class, Image / Secondary Image with alt text.
    string? Body = null,
    string? CssClass = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null) : IRequest<CmsComponentCategoryDto>;

public class SaveCmsComponentCategoryCommandValidator : AbstractValidator<SaveCmsComponentCategoryCommand>
{
    public SaveCmsComponentCategoryCommandValidator()
    {
        RuleFor(x => x.ComponentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
        RuleFor(x => x.CssClass).MaximumLength(200);
        RuleFor(x => x.ImageAlt).MaximumLength(300);
        RuleFor(x => x.Image2Alt).MaximumLength(300);
    }
}

public class SaveCmsComponentCategoryCommandHandler : IRequestHandler<SaveCmsComponentCategoryCommand, CmsComponentCategoryDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsComponentCategoryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentCategoryDto> Handle(SaveCmsComponentCategoryCommand r, CancellationToken ct)
    {
        if (!await _db.CMSComponents.AnyAsync(c => c.Id == r.ComponentId, ct))
            throw new NotFoundException(nameof(CMSComponent), r.ComponentId);

        CMSComponentCategory e;
        if (r.Id is { } id)
        {
            e = await _db.CMSComponentCategories.FirstOrDefaultAsync(c => c.Id == id && c.ComponentId == r.ComponentId, ct)
                ?? throw new NotFoundException(nameof(CMSComponentCategory), id);
        }
        else
        {
            var max = await _db.CMSComponentCategories.Where(c => c.ComponentId == r.ComponentId).MaxAsync(c => (int?)c.DisplayOrder, ct) ?? -1;
            e = new CMSComponentCategory { ComponentId = r.ComponentId, DisplayOrder = max + 1 };
            _db.CMSComponentCategories.Add(e);
        }

        e.Name = r.Name.Trim();
        e.Slug = string.IsNullOrWhiteSpace(r.Slug) ? null : r.Slug.Trim();
        e.Summary = r.Summary;
        e.Body = string.IsNullOrWhiteSpace(r.Body) ? null : r.Body;
        e.CssClass = Clean(r.CssClass);
        e.ImageMediaId = await MediaOrNullAsync(r.ImageMediaId, ct);
        e.ImageAlt = Clean(r.ImageAlt);
        e.Image2MediaId = await MediaOrNullAsync(r.Image2MediaId, ct);
        e.Image2Alt = Clean(r.Image2Alt);
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;
        if (r.Extra is not null) e.ExtraJson = CmsExtraFields.SerializeValues(r.Extra, CmsExtraFields.CategoryCatalog);

        await _db.SaveChangesAsync(ct);
        e.ImageMedia = e.ImageMediaId is { } i1 ? await _db.Media.AsNoTracking().FirstOrDefaultAsync(m => m.Id == i1, ct) : null;
        e.Image2Media = e.Image2MediaId is { } i2 ? await _db.Media.AsNoTracking().FirstOrDefaultAsync(m => m.Id == i2, ct) : null;
        var dto = CmsComponentCategoryDto.From(e);
        await ComponentQuery.FillUploadsAsync(_db, new[] { dto }, ct);
        return dto;
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private async Task<Guid?> MediaOrNullAsync(Guid? id, CancellationToken ct)
    {
        if (id is not { } mediaId) return null;
        return await _db.Media.AnyAsync(m => m.Id == mediaId, ct) ? mediaId : throw new NotFoundException(nameof(Media), mediaId);
    }
}

