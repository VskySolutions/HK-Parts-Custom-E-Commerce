using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

public record GetCmsComponentEntryQuery(Guid Id) : IRequest<CmsComponentEntryDto>;

public class GetCmsComponentEntryQueryHandler : IRequestHandler<GetCmsComponentEntryQuery, CmsComponentEntryDto>
{
    private readonly IApplicationDbContext _db;
    public GetCmsComponentEntryQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CmsComponentEntryDto> Handle(GetCmsComponentEntryQuery request, CancellationToken ct)
    {
        var e = await _db.CMSComponentEntries.AsNoTracking().WithDetails().FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CMSComponentEntry), request.Id);
        var dto = CmsComponentEntryDto.From(e);
        await CommentCounts.FillAsync(_db, new[] { dto }, ct);
        await ComponentQuery.FillUploadsAsync(_db, new[] { dto }, ct);
        return dto;
    }
}

