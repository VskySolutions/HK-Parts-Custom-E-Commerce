using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// The system settings of one scope, ordered tab → group → sort. Null store = the "all stores" defaults.
/// For a store, every default is listed too: a store row replaces its default (<see cref="SystemSettingDto.OverridesDefault"/>),
/// otherwise the default is shown as <see cref="SystemSettingDto.Inherited"/>, so a store never shows an empty page
/// (PHP kept a full copy per store).
/// </summary>
public record GetSystemSettingsQuery(Guid? StoreId = null) : IRequest<IReadOnlyList<SystemSettingDto>>;

public class GetSystemSettingsQueryHandler : IRequestHandler<GetSystemSettingsQuery, IReadOnlyList<SystemSettingDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSystemSettingsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(GetSystemSettingsQuery request, CancellationToken cancellationToken)
    {
        var rows = await _db.SystemSettings
            .AsNoTracking()
            .Where(s => s.StoreId == null || (request.StoreId != null && s.StoreId == request.StoreId))
            .ToListAsync(cancellationToken);

        return SystemSettingScope.Merge(rows, request.StoreId);
    }
}

internal static class SystemSettingScope
{
    /// <summary>Merges "all stores" rows with one store's rows (see <see cref="GetSystemSettingsQuery"/>).</summary>
    public static IReadOnlyList<SystemSettingDto> Merge(IEnumerable<SystemSetting> rows, Guid? storeId)
    {
        var all = rows.ToList();
        IEnumerable<SystemSettingDto> result;
        if (storeId is null)
        {
            result = all.Where(r => r.StoreId == null).Select(SystemSettingDto.From);
        }
        else
        {
            var defaults = all.Where(r => r.StoreId == null)
                .ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);
            var own = all.Where(r => r.StoreId == storeId).ToList();
            var ownCodes = new HashSet<string>(own.Select(r => r.Code), StringComparer.OrdinalIgnoreCase);

            result = own.Select(r =>
                {
                    var dto = SystemSettingDto.From(r);
                    dto.OverridesDefault = defaults.ContainsKey(r.Code);
                    return dto;
                })
                .Concat(defaults.Values.Where(d => !ownCodes.Contains(d.Code)).Select(d =>
                {
                    var dto = SystemSettingDto.From(d);
                    dto.Inherited = true;
                    return dto;
                }));
        }

        return result
            .OrderBy(s => s.Tab).ThenBy(s => s.Group).ThenBy(s => s.Sort).ThenBy(s => s.Name)
            .ToList();
    }
}
