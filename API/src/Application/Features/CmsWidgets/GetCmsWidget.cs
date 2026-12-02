using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsWidgets;

public record GetCmsWidgetQuery(Guid Id) : IRequest<CmsWidgetDto>;

public class GetCmsWidgetQueryHandler : IRequestHandler<GetCmsWidgetQuery, CmsWidgetDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsWidgetQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsWidgetDto> Handle(GetCmsWidgetQuery request, CancellationToken ct)
    {
        var w = await _db.CMSWidgets.AsNoTracking().WithDetails().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSWidget), request.Id);
        return CmsWidgetDto.From(w);
    }
}

