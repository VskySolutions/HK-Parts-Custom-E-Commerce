using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.CmsPages;

/// <summary>Creates a new CMS content page. The slug is auto-derived from the title when left blank and
/// must be unique among live pages. A new page goes last among its siblings when no order is given.</summary>
public record CreateCmsPageCommand(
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

public class CreateCmsPageCommandValidator : AbstractValidator<CreateCmsPageCommand>
{
    public CreateCmsPageCommandValidator() => CmsPageInputRules.Apply(this);
}

public class CreateCmsPageCommandHandler : IRequestHandler<CreateCmsPageCommand, CmsPageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public CreateCmsPageCommandHandler(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<CmsPageDto> Handle(CreateCmsPageCommand request, CancellationToken cancellationToken)
    {
        var entity = new CMSPage { IsSystemPage = false };
        await CmsPageWriter.ApplyAsync(_db, entity, request, CmsPageRules.IsSuperAdmin(_user), isCreate: true, cancellationToken);

        if (request.DisplayOrder == 0)
        {
            var last = await _db.CMSPages.Where(p => p.ParentId == request.ParentId)
                .Select(p => (int?)p.DisplayOrder).MaxAsync(cancellationToken);
            entity.DisplayOrder = last is int n ? n + 1 : 0;
        }

        _db.CMSPages.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var saved = await _db.CMSPages.AsNoTracking().WithDetails().FirstAsync(p => p.Id == entity.Id, cancellationToken);
        var dto = CmsPageDto.From(saved);
        await CmsPageDto.FillUploadsAsync(_db, new[] { dto }, cancellationToken);
        return dto;
    }
}
