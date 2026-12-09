using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>Transitions a CMS page's publish lifecycle (Draft / Published / Archived).</summary>
public record SetCmsPageStatusCommand(Guid Id, CmsContentStatus Status) : IRequest<CmsPageDto>;

public class SetCmsPageStatusCommandValidator : AbstractValidator<SetCmsPageStatusCommand>
{
    public SetCmsPageStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class SetCmsPageStatusCommandHandler : IRequestHandler<SetCmsPageStatusCommand, CmsPageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public SetCmsPageStatusCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<CmsPageDto> Handle(SetCmsPageStatusCommand request, CancellationToken cancellationToken)
    {
        var page = await _db.CMSPages
            .WithDetails()
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CMSPage), request.Id);

        if (!page.CanEdit && !CmsPageRules.IsSuperAdmin(_user))
            throw new ForbiddenAccessException("This page is locked and can't be edited.");

        page.Status = request.Status;

        await _db.SaveChangesAsync(cancellationToken);
        return CmsPageDto.From(page);
    }
}
