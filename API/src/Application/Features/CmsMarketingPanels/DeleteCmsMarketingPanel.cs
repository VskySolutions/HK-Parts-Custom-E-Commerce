using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

public record DeleteCmsMarketingPanelCommand(Guid Id) : IRequest;

public class DeleteCmsMarketingPanelCommandHandler : IRequestHandler<DeleteCmsMarketingPanelCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsMarketingPanelCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsMarketingPanelCommand request, CancellationToken ct)
    {
        var e = await _db.CMSMarketingPanels.FirstOrDefaultAsync(p => p.Id == request.Id, ct);
        if (e is null) return;
        _db.CMSMarketingPanels.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}

