using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// Saves setting values by code for one scope (PHP "Save Settings"). Values are trimmed, each change is
/// written to the settings change history, and the read cache is flushed. For a store, a code it does not
/// have yet gets a store row copied from the "all stores" definition (an override); an unchanged inherited
/// value stays inherited.
/// </summary>
public record SaveSystemSettingValuesCommand(Guid? StoreId, IReadOnlyDictionary<string, string?> Values, string Scope = SystemSettingScopes.System)
    : IRequest<IReadOnlyList<SystemSettingDto>>;

/// <summary>Removes a store's override of one code, so the "all stores" value applies to it again.</summary>
public record ResetSystemSettingValueCommand(Guid StoreId, string Code) : IRequest<IReadOnlyList<SystemSettingDto>>;

public class SaveSystemSettingValuesCommandValidator : AbstractValidator<SaveSystemSettingValuesCommand>
{
    public SaveSystemSettingValuesCommandValidator() => RuleFor(x => x.Values).NotNull();
}

public class SaveSystemSettingValuesCommandHandler
    : IRequestHandler<SaveSystemSettingValuesCommand, IReadOnlyList<SystemSettingDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;
    private readonly ISettingsService _settings;

    public SaveSystemSettingValuesCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings,
        ICurrentUserService current, IDateTimeProvider clock, ISettingsService settings)
    {
        _db = db;
        _systemSettings = systemSettings;
        _current = current;
        _clock = clock;
        _settings = settings;
    }

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(SaveSystemSettingValuesCommand request, CancellationToken cancellationToken)
    {
        if (request.StoreId is { } sid && !await _db.Stores.AnyAsync(s => s.Id == sid, cancellationToken))
            throw new NotFoundException(nameof(Store), sid);

        var scope = SystemSettingScope.Normalize(request.Scope);
        var rows = await SystemSettingScope.Rows(_db.SystemSettings, scope, request.StoreId)
            .ToListAsync(cancellationToken);
        var own = rows.Where(r => r.StoreId == request.StoreId)
            .ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);
        var defaults = request.StoreId is null
            ? new Dictionary<string, SystemSetting>(StringComparer.OrdinalIgnoreCase)
            : rows.Where(r => r.StoreId == null).ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);

        var unknown = request.Values.Keys.Where(k => !own.ContainsKey(k) && !defaults.ContainsKey(k)).ToList();
        if (unknown.Count > 0)
            throw new NotFoundException($"Unknown system setting codes: {string.Join(", ", unknown)}.");

        // Linked global settings (social links, robots.txt) compare against their live value in Branding / SEO.
        var live = rows.Where(r => r.StoreId == null).Select(SystemSettingDto.From).ToList();
        await GlobalSettingLinks.OverlayAsync(_db, _settings, live, cancellationToken);
        var liveValues = live.Where(d => d.LinkedTo is not null).ToDictionary(d => d.Code, d => d.Value, StringComparer.OrdinalIgnoreCase);
        var linkedChanges = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var super = SystemSettingScope.IsSuperAdmin(_current);

        foreach (var (code, raw) in request.Values)
        {
            var value = SystemSettingOptions.Clean(raw);
            // PHP saveConfig: the contact list is stored without spaces.
            if (value is not null && string.Equals(code, GlobalSettingCodes.ContactToEmail, StringComparison.OrdinalIgnoreCase))
                value = value.Replace(" ", string.Empty);
            var definition = own.TryGetValue(code, out var existing) ? existing : defaults[code];

            if (liveValues.TryGetValue(code, out var current))
            {
                if (Same(current, value)) continue;
                if (request.StoreId is not null)
                    throw new ConflictException($"'{definition.Name}' is site-wide ({GlobalSettingLinks.LinkedTo(code)}); change it on the all-stores view.");
                if (definition.Restricted && !super)
                    throw new ForbiddenAccessException($"'{definition.Name}' is restricted: only a SuperAdmin can change it.");
                AddHistory(definition, current, value);
                definition.Value = value;
                linkedChanges[code] = value;
                continue;
            }

            if (!Same(definition.Value, value) && definition.Restricted && !super)
                throw new ForbiddenAccessException($"'{definition.Name}' is restricted: only a SuperAdmin can change it.");

            if (!own.TryGetValue(code, out var row))
            {
                var template = defaults[code];
                if (Same(template.Value, value)) continue; // unchanged inherited value: keep inheriting
                row = SystemSettingMapping.CopyFor(template, request.StoreId);
                _db.SystemSettings.Add(row);
                rows.Add(row);
                own[code] = row;
                AddHistory(row, template.Value, value);
                row.Value = value;
                continue;
            }

            if (Same(row.Value, value)) continue;
            AddHistory(row, row.Value, value);
            row.Value = value;
        }

        if (linkedChanges.Count > 0) await GlobalSettingLinks.WriteAsync(_db, _settings, linkedChanges, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();

        var result = SystemSettingScope.Merge(rows, request.StoreId);
        await SystemSettingScope.DecorateAsync(_db, _settings, _current, result, cancellationToken);
        return result;
    }

    private static bool Same(string? a, string? b) => string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.Ordinal);

    private void AddHistory(SystemSetting row, string? previous, string? value) =>
        _db.SettingsChangeHistory.Add(new SettingsChangeHistory
        {
            SettingKey = SystemSettingOptions.HistoryKey(row.Code, row.StoreId, row.Scope),
            PreviousValue = previous,
            NewValue = value,
            ChangedOnUtc = _clock.UtcNow,
            ActorId = _current.UserId,
            ActorName = _current.Email,
        });
}

public class ResetSystemSettingValueCommandHandler
    : IRequestHandler<ResetSystemSettingValueCommand, IReadOnlyList<SystemSettingDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;
    private readonly ISettingsService _settings;

    public ResetSystemSettingValueCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings,
        ICurrentUserService current, IDateTimeProvider clock, ISettingsService settings)
    {
        _db = db;
        _systemSettings = systemSettings;
        _current = current;
        _clock = clock;
        _settings = settings;
    }

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(ResetSystemSettingValueCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var row = await _db.SystemSettings.FirstOrDefaultAsync(s => s.StoreId == request.StoreId && s.Code == code, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemSetting), code);
        var fallback = await _db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.StoreId == null && s.Code == code, cancellationToken)
            ?? throw new ConflictException($"'{code}' exists only for this store, so there is no default to reset to. Delete it instead.");
        if (row.Restricted && !Same(row.Value, fallback.Value) && !SystemSettingScope.IsSuperAdmin(_current))
            throw new ForbiddenAccessException($"'{row.Name}' is restricted: only a SuperAdmin can change it.");

        _db.SettingsChangeHistory.Add(new SettingsChangeHistory
        {
            SettingKey = SystemSettingOptions.HistoryKey(row.Code, row.StoreId, row.Scope),
            PreviousValue = row.Value,
            NewValue = fallback.Value,
            ChangedOnUtc = _clock.UtcNow,
            ActorId = _current.UserId,
            ActorName = _current.Email,
        });
        _db.SystemSettings.Remove(row);
        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();

        var rows = await SystemSettingScope.Rows(_db.SystemSettings.AsNoTracking(), row.Scope, request.StoreId)
            .ToListAsync(cancellationToken);
        var result = SystemSettingScope.Merge(rows, request.StoreId);
        await SystemSettingScope.DecorateAsync(_db, _settings, _current, result, cancellationToken);
        return result;
    }

    private static bool Same(string? a, string? b) => string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.Ordinal);
}
