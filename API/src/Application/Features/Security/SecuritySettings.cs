using System.Globalization;
using FluentValidation;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Security;

/// <summary>Admin two-factor settings (PHP Security → "Two Factor Authentication Settings").</summary>
public class SecuritySettingsDto
{
    /// <summary>PHP <c>firewall_enabled</c>: staff logins from an untrusted IP must enter an emailed code.</summary>
    public bool TwoFactorEnabled { get; set; }

    /// <summary>PHP <c>firewall_valid_days</c>: how long a verified IP stays trusted (old site default 365).</summary>
    public int ValidDays { get; set; } = SecuritySettingsStore.DefaultValidDays;
}

public static class SecuritySettingsStore
{
    public const string EnabledKey = "Security.TwoFactor.Enabled";
    public const string ValidDaysKey = "Security.TwoFactor.ValidDays";
    public const int DefaultValidDays = 365;
    public const int MaxValidDays = 3650;

    public static async Task<SecuritySettingsDto> ReadAsync(ISettingsService settings, CancellationToken ct)
    {
        var enabled = await settings.GetValueAsync(EnabledKey, ct);
        var days = await settings.GetValueAsync(ValidDaysKey, ct);
        return new SecuritySettingsDto
        {
            TwoFactorEnabled = enabled is not null && (enabled == "1" || enabled.Equals("true", StringComparison.OrdinalIgnoreCase)),
            ValidDays = int.TryParse(days, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) && d > 0
                ? Math.Min(d, MaxValidDays)
                : DefaultValidDays,
        };
    }
}

public record GetSecuritySettingsQuery : IRequest<SecuritySettingsDto>;

public class GetSecuritySettingsQueryHandler : IRequestHandler<GetSecuritySettingsQuery, SecuritySettingsDto>
{
    private readonly ISettingsService _settings;

    public GetSecuritySettingsQueryHandler(ISettingsService settings) => _settings = settings;

    public Task<SecuritySettingsDto> Handle(GetSecuritySettingsQuery request, CancellationToken cancellationToken)
        => SecuritySettingsStore.ReadAsync(_settings, cancellationToken);
}

public record UpdateSecuritySettingsCommand(bool TwoFactorEnabled, int ValidDays) : IRequest<SecuritySettingsDto>;

public class UpdateSecuritySettingsCommandValidator : AbstractValidator<UpdateSecuritySettingsCommand>
{
    public UpdateSecuritySettingsCommandValidator()
        => RuleFor(x => x.ValidDays).InclusiveBetween(1, SecuritySettingsStore.MaxValidDays);
}

public class UpdateSecuritySettingsCommandHandler : IRequestHandler<UpdateSecuritySettingsCommand, SecuritySettingsDto>
{
    private readonly ISettingsService _settings;

    public UpdateSecuritySettingsCommandHandler(ISettingsService settings) => _settings = settings;

    public async Task<SecuritySettingsDto> Handle(UpdateSecuritySettingsCommand request, CancellationToken cancellationToken)
    {
        await _settings.SetAsync(SecuritySettingsStore.EnabledKey, request.TwoFactorEnabled ? "true" : "false", cancellationToken);
        await _settings.SetAsync(SecuritySettingsStore.ValidDaysKey,
            request.ValidDays.ToString(CultureInfo.InvariantCulture), cancellationToken);
        return await SecuritySettingsStore.ReadAsync(_settings, cancellationToken);
    }
}
