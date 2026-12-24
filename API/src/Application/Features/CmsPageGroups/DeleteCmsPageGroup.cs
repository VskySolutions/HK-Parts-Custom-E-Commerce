using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HKPartsEcommerce.Application.Features.CmsPageGroups;

/// <summary>Soft-deletes a CMS page group (idempotent). Pages keep their (now dangling) group id and
/// simply drop out of the grouped footer/nav until reassigned.</summary>
public record DeleteCmsPageGroupCommand(Guid Id) : IRequest;

public class DeleteCmsPageGroupCommandHandler : IRequestHandler<DeleteCmsPageGroupCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteCmsPageGroupCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsPageGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.CMSPageGroups.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken);

        if (entity is null)
            return;

        var associatedPages = await _db.CMSPages.Where(p => p.PageGroupId == request.Id && !p.Deleted).Select(t => t.Title).ToListAsync(cancellationToken);

        if (associatedPages.Any())
        {
            var pageNames = string.Join("\n", associatedPages);

            throw new ConflictException(
                $"Cannot delete this page group because it is associated with the following pages:\n{pageNames}"
            );
        }

        _db.CMSPageGroups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
