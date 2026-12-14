using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// The settings of one page (<paramref name="Scope"/>: system or global) for one store scope, ordered tab → group →
/// sort. Null store = the "all stores" defaults. For a store, every default is listed too: a store row replaces its
/// default (<see cref="SystemSettingDto.OverridesDefault"/>), otherwise the default is shown as
/// <see cref="SystemSettingDto.Inherited"/>, so a store never shows an empty page (PHP kept a full copy per store).
/// Restricted values are read-only for everyone but a SuperAdmin; linked global values come from their real home.
/// </summary>
public record GetSystemSettingsQuery(Guid? StoreId = null, string Scope = SystemSettingScopes.System)
    : IRequest<IReadOnlyList<SystemSettingDto>>;

public class GetSystemSettingsQueryHandler : IRequestHandler<GetSystemSettingsQuery, IReadOnlyList<SystemSettingDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ISettingsService _settings;

    public GetSystemSettingsQueryHandler(IApplicationDbContext db, ICurrentUserService current, ISettingsService settings)
    {
        _db = db;
        _current = current;
        _settings = settings;
    }

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(GetSystemSettingsQuery request, CancellationToken cancellationToken)
    {
        var rows = await SystemSettingScope.Rows(_db.SystemSettings.AsNoTracking(), request.Scope, request.StoreId)
            .ToListAsync(cancellationToken);

        var list = SystemSettingScope.Merge(rows, request.StoreId);
        await SystemSettingScope.DecorateAsync(_db, _settings, _current, list, cancellationToken);
        return list;
    }
}

internal static class SystemSettingScope
{
    public static string Normalize(string? scope)
        => string.Equals(scope, SystemSettingScopes.Global, StringComparison.OrdinalIgnoreCase) ? SystemSettingScopes.Global : SystemSettingScopes.System;

    /// <summary>The "all stores" rows plus one store's rows, of one page.</summary>
    public static IQueryable<SystemSetting> Rows(IQueryable<SystemSetting> q, string scope, Guid? storeId)
    {
        var s = Normalize(scope);
        return q.Where(x => x.Scope == s && (x.StoreId == null || (storeId != null && x.StoreId == storeId)));
    }

    public static bool IsSuperAdmin(ICurrentUserService user) => user.IsInRole("SuperAdmin");

    /// <summary>Read-only flags (Restricted) and the live values of linked global settings.</summary>
    public static async Task DecorateAsync(IApplicationDbContext db, ISettingsService settings, ICurrentUserService user,
        IReadOnlyList<SystemSettingDto> list, CancellationToken ct)
    {
        var super = IsSuperAdmin(user);
        foreach (var d in list) d.ReadOnly = d.Restricted && !super;
        await GlobalSettingLinks.OverlayAsync(db, settings, list, ct);
    }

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
