using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

public record DeleteCmsWidgetCommand(Guid Id) : IRequest;

public class DeleteCmsWidgetCommandHandler : IRequestHandler<DeleteCmsWidgetCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsWidgetCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsWidgetCommand request, CancellationToken ct)
    {
        var e = await _db.CMSWidgets.Include(w => w.Pages).FirstOrDefaultAsync(w => w.Id == request.Id, ct);
        if (e is null) return;
        _db.CMSWidgetPages.RemoveRange(e.Pages);
        _db.CMSWidgets.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

