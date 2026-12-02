using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Overlays;

public record DeleteOverlayCommand(Guid Id) : IRequest;

public class DeleteOverlayCommandHandler : IRequestHandler<DeleteOverlayCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteOverlayCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteOverlayCommand request, CancellationToken ct)
    {
        var e = await _db.Overlays.FirstOrDefaultAsync(o => o.Id == request.Id, ct);
        if (e is null) return;
        _db.Overlays.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

