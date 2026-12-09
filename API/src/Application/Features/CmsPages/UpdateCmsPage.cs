using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>Updates an existing CMS content page. <see cref="CMSPage.IsSystemPage"/> is never changed here.
/// Pages with "Can Edit?" off can only be changed by SuperAdmin.</summary>
public record UpdateCmsPageCommand(
    Guid Id,
    string Title,
    string? Slug = null,
    string? Body = null,
    CmsContentStatus Status = CmsContentStatus.Draft,
    Guid? PageGroupId = null,
    int DisplayOrder = 0,
    bool ShowInTopBar = false,
    bool ShowInFooter = true,
    Guid? ParentId = null,
    string? Template = null,
    string? CssClass = null,
    string? MenuText = null,
    bool DisplayInSitemap = true,
    string? ShortDescription = null,
    Guid? ImageMediaId = null,
    string? ImageAlt = null,
    Guid? Image2MediaId = null,
    string? Image2Alt = null,
    string? Embed = null,
    string? Styles = null,
    string? Scripts = null,
    DateTime? ActiveAtUtc = null,
    DateTime? ExpireAtUtc = null,
    bool? CanEdit = null,
    bool? CanDelete = null,
    bool? CanEditUrl = null,
    bool? CanStyle = null,
    bool? CanScript = null,
    bool? CanHaveSubpages = null,
    List<CmsPageTabDto>? Tabs = null,
    Dictionary<string, string?>? Extra = null) : IRequest<CmsPageDto>, ICmsPageInput;

public class UpdateCmsPageCommandValidator : AbstractValidator<UpdateCmsPageCommand>
{
    public UpdateCmsPageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        CmsPageInputRules.Apply(this);
    }
}

public class UpdateCmsPageCommandHandler : IRequestHandler<UpdateCmsPageCommand, CmsPageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateCmsPageCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<CmsPageDto> Handle(UpdateCmsPageCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.CMSPages.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CMSPage), request.Id);

        var isSuper = CmsPageRules.IsSuperAdmin(_user);
        if (!entity.CanEdit && !isSuper)
            throw new ForbiddenAccessException("This page is locked and can't be edited.");

        await CmsPageWriter.ApplyAsync(_db, entity, request, isSuper, isCreate: false, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var saved = await _db.CMSPages.AsNoTracking().WithDetails().FirstAsync(p => p.Id == entity.Id, cancellationToken);
        var dto = CmsPageDto.From(saved);
        await CmsPageDto.FillUploadsAsync(_db, new[] { dto }, cancellationToken);
        return dto;
    }
}
