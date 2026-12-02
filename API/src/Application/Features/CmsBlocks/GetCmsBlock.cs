using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsBlocks;

public record GetCmsBlockQuery(Guid Id) : IRequest<CmsBlockDto>;

public class GetCmsBlockQueryHandler : IRequestHandler<GetCmsBlockQuery, CmsBlockDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsBlockQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsBlockDto> Handle(GetCmsBlockQuery request, CancellationToken ct)
    {
        var b = await _db.CMSContentBlocks.AsNoTracking().Include(x => x.ImageMedia).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSContentBlock), request.Id);
        return CmsBlockDto.From(b);
    }
}

