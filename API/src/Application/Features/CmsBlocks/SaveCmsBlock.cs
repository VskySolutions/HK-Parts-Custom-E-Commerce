using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

/// <summary>Creates (Id null) or updates a block. Alias must be unique.</summary>
public record SaveCmsBlockCommand(
    Guid? Id,
    string Name,
    string Alias,
    string? Body = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    bool IsActive = true) : IRequest<CmsBlockDto>;

public class SaveCmsBlockCommandValidator : AbstractValidator<SaveCmsBlockCommand>
{
    public SaveCmsBlockCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Alias).NotEmpty().MaximumLength(150)
            .Matches("^[a-zA-Z0-9_-]+$").WithMessage("Alias may contain only letters, numbers, '-' and '_'.");
        RuleFor(x => x.ImageAlt).MaximumLength(300);
    }
}

public class SaveCmsBlockCommandHandler : IRequestHandler<SaveCmsBlockCommand, CmsBlockDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCmsBlockCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsBlockDto> Handle(SaveCmsBlockCommand request, CancellationToken ct)
    {
        var alias = request.Alias.Trim();
        if (await _db.CMSContentBlocks.AnyAsync(b => b.Alias == alias && b.Id != request.Id, ct))
            throw new ConflictException($"A block with alias '{alias}' already exists.");

        CMSContentBlock entity;
        if (request.Id is { } id)
        {
            entity = await _db.CMSContentBlocks.FirstOrDefaultAsync(b => b.Id == id, ct)
                ?? throw new NotFoundException(nameof(CMSContentBlock), id);
        }
        else
        {
            entity = new CMSContentBlock();
            _db.CMSContentBlocks.Add(entity);
        }

        entity.Name = request.Name.Trim();
        entity.Alias = alias;
        entity.Body = request.Body;
        entity.ImageMediaId = request.ImageMediaId;
        entity.ImageAlt = request.ImageAlt;
        entity.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return await new GetCmsBlockQueryHandler(_db).Handle(new GetCmsBlockQuery(entity.Id), ct);
    }
}

