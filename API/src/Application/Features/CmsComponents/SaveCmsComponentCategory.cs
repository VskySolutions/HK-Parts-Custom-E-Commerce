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
    Dictionary<string, string?>? Extra = null) : IRequest<CmsComponentCategoryDto>;

public class SaveCmsComponentCategoryCommandValidator : AbstractValidator<SaveCmsComponentCategoryCommand>
{
    public SaveCmsComponentCategoryCommandValidator()
    {
        RuleFor(x => x.ComponentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200);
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
        if (r.DisplayOrder.HasValue) e.DisplayOrder = r.DisplayOrder.Value;
        e.IsActive = r.IsActive;
        if (r.Extra is not null) e.ExtraJson = CmsExtraFields.SerializeValues(r.Extra, CmsExtraFields.CategoryCatalog);

        await _db.SaveChangesAsync(ct);
        var dto = CmsComponentCategoryDto.From(e);
        await ComponentQuery.FillUploadsAsync(_db, new[] { dto }, ct);
        return dto;
    }
}

