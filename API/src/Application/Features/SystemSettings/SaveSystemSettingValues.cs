using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// Saves setting values by code for one scope (PHP "Save Settings"). Values are trimmed, each change is
/// written to the settings change history, and the read cache is flushed.
/// </summary>
public record SaveSystemSettingValuesCommand(Guid? StoreId, IReadOnlyDictionary<string, string?> Values)
    : IRequest<IReadOnlyList<SystemSettingDto>>;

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

    public SaveSystemSettingValuesCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings,
        ICurrentUserService current, IDateTimeProvider clock)
    {
        _db = db;
        _systemSettings = systemSettings;
        _current = current;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SystemSettingDto>> Handle(SaveSystemSettingValuesCommand request, CancellationToken cancellationToken)
    {
        var rows = await _db.SystemSettings
            .Where(s => s.StoreId == request.StoreId)
            .ToListAsync(cancellationToken);
        var byCode = rows.ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);

        var unknown = request.Values.Keys.Where(k => !byCode.ContainsKey(k)).ToList();
        if (unknown.Count > 0)
            throw new NotFoundException($"Unknown system setting codes: {string.Join(", ", unknown)}.");

        foreach (var (code, raw) in request.Values)
        {
            var row = byCode[code];
            var value = SystemSettingOptions.Clean(raw);
            if (string.Equals(row.Value ?? string.Empty, value ?? string.Empty, StringComparison.Ordinal))
                continue;

            _db.SettingsChangeHistory.Add(new SettingsChangeHistory
            {
                SettingKey = SystemSettingOptions.HistoryKey(row.Code, row.StoreId),
                PreviousValue = row.Value,
                NewValue = value,
                ChangedOnUtc = _clock.UtcNow,
                ActorId = _current.UserId,
                ActorName = _current.Email,
            });
            row.Value = value;
        }

        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();

        return rows
            .OrderBy(s => s.Tab).ThenBy(s => s.Group).ThenBy(s => s.Sort).ThenBy(s => s.Name)
            .Select(SystemSettingDto.From)
            .ToList();
    }
}
