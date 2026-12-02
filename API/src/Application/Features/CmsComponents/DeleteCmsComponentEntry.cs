using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record DeleteCmsComponentEntryCommand(Guid Id) : IRequest;

public class DeleteCmsComponentEntryCommandHandler : IRequestHandler<DeleteCmsComponentEntryCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsComponentEntryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsComponentEntryCommand request, CancellationToken ct)
    {
        var e = await _db.CMSComponentEntries
            .Include(x => x.Products).Include(x => x.ProductCategories).Include(x => x.Pages)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (e is null) return;
        // Soft delete keeps the row, so drop link rows explicitly.
        _db.CMSComponentEntryProducts.RemoveRange(e.Products);
        _db.CMSComponentEntryCategories.RemoveRange(e.ProductCategories);
        _db.CMSComponentEntryPages.RemoveRange(e.Pages);
        _db.CMSComponentEntries.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

