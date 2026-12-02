using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

public record DeleteCmsBlockCommand(Guid Id) : IRequest;

public class DeleteCmsBlockCommandHandler : IRequestHandler<DeleteCmsBlockCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsBlockCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsBlockCommand request, CancellationToken ct)
    {
        var entity = await _db.CMSContentBlocks.FirstOrDefaultAsync(b => b.Id == request.Id, ct);
        if (entity is null) return;
        _db.CMSContentBlocks.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}

