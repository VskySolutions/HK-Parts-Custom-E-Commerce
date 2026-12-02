using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

/// <summary>Soft-deletes a category; its entries become uncategorised.</summary>
public record DeleteCmsComponentCategoryCommand(Guid Id) : IRequest;

public class DeleteCmsComponentCategoryCommandHandler : IRequestHandler<DeleteCmsComponentCategoryCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsComponentCategoryCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsComponentCategoryCommand request, CancellationToken ct)
    {
        var e = await _db.CMSComponentCategories.FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (e is null) return;
        var entries = await _db.CMSComponentEntries.Where(x => x.CategoryId == e.Id).ToListAsync(ct);
        foreach (var en in entries) en.CategoryId = null;
        _db.CMSComponentCategories.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

