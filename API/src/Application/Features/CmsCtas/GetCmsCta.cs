using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsCtas;

public record GetCmsCtaQuery(Guid Id) : IRequest<CmsCtaDto>;

public class GetCmsCtaQueryHandler : IRequestHandler<GetCmsCtaQuery, CmsCtaDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsCtaQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsCtaDto> Handle(GetCmsCtaQuery request, CancellationToken ct)
    {
        var c = await _db.CMSCtas.AsNoTracking().WithDetails().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSCta), request.Id);
        return CmsCtaDto.From(c);
    }
}

