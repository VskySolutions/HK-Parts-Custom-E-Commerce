using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Creates (Id null) or updates a component definition. Alias must be unique.</summary>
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
    bool IsActive = true) : IRequest<CmsComponentDto>;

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

        await _db.SaveChangesAsync(ct);
        return await new GetCmsComponentQueryHandler(_db).Handle(new GetCmsComponentQuery(e.Id), ct);
    }
}

