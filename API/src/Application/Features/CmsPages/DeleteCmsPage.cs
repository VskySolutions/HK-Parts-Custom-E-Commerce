using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>Soft-deletes a CMS page (idempotent for missing pages). Pre-seeded system pages are protected
/// and cannot be deleted.</summary>
public record DeleteCmsPageCommand(Guid Id) : IRequest;

public class DeleteCmsPageCommandHandler : IRequestHandler<DeleteCmsPageCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public DeleteCmsPageCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(DeleteCmsPageCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.CMSPages
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

        if (entity is null)
            return;

        if (entity.IsSystemPage)
            throw new ConflictException("This is a protected system page and cannot be deleted.");

        if (!entity.CanDelete && !CmsPageRules.IsSuperAdmin(_user))
            throw new ConflictException("This page is locked and can't be deleted.");

        // Sub-pages move up to the deleted page's parent so none are orphaned.
        var children = await _db.CMSPages.Where(p => p.ParentId == entity.Id).ToListAsync(cancellationToken);
        foreach (var child in children) child.ParentId = entity.ParentId;

        _db.CMSPages.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
