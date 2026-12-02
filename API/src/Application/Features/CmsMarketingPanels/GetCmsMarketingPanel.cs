using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsMarketingPanels;

public record GetCmsMarketingPanelQuery(Guid Id) : IRequest<CmsMarketingPanelDto>;

public class GetCmsMarketingPanelQueryHandler : IRequestHandler<GetCmsMarketingPanelQuery, CmsMarketingPanelDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsMarketingPanelQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsMarketingPanelDto> Handle(GetCmsMarketingPanelQuery request, CancellationToken ct)
    {
        var p = await _db.CMSMarketingPanels.AsNoTracking().WithMedia().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSMarketingPanel), request.Id);
        return CmsMarketingPanelDto.From(p);
    }
}

