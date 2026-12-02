using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

public record DeleteCmsCtaCommand(Guid Id) : IRequest;

public class DeleteCmsCtaCommandHandler : IRequestHandler<DeleteCmsCtaCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsCtaCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsCtaCommand request, CancellationToken ct)
    {
        var e = await _db.CMSCtas.Include(c => c.Pages).FirstOrDefaultAsync(c => c.Id == request.Id, ct);
        if (e is null) return;
        // Soft delete keeps the parent row, so drop its page links explicitly.
        _db.CMSCtaPages.RemoveRange(e.Pages);
        _db.CMSCtas.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

