using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>All system settings of one scope (null store = the "all stores" defaults), ordered tab → group → sort.</summary>
public record GetSystemSettingsQuery(Guid? StoreId = null) : IRequest<IReadOnlyList<SystemSettingDto>>;

public class GetSystemSettingsQueryHandler : IRequestHandler<GetSystemSettingsQuery, IReadOnlyList<SystemSettingDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSystemSettingsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(GetSystemSettingsQuery request, CancellationToken cancellationToken)
    {
        var rows = await _db.SystemSettings
            .AsNoTracking()
            .Where(s => s.StoreId == request.StoreId)
            .OrderBy(s => s.Tab).ThenBy(s => s.Group).ThenBy(s => s.Sort).ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(SystemSettingDto.From).ToList();
    }
}
