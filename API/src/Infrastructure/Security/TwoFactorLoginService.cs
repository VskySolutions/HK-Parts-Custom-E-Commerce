using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Security;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Security;

/// <summary>
/// Email two-factor for staff logins (PHP <c>TwoFactorAuth</c>): 5-digit code, valid 25 minutes, trusted IP
/// for <c>Security.TwoFactor.ValidDays</c>. Unlike the old site the code is hashed, tied to its challenge
/// (not looked up by code alone) and burned after 5 wrong tries, and there is no hard-coded bypass account.
/// </summary>
public class TwoFactorLoginService : ITwoFactorLoginService
{
    public const string TemplateKey = "account.two-factor-code";
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromSeconds(1500); // PHP: time() + 1500
    private const int MaxFailedAttempts = 5;

    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly IJwtTokenService _tokens;
    private readonly IEmailTemplateSender _templates;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<TwoFactorLoginService> _logger;

    public TwoFactorLoginService(IApplicationDbContext db, ISettingsService settings, IJwtTokenService tokens,
        IEmailTemplateSender templates, IDateTimeProvider clock, ILogger<TwoFactorLoginService> logger)
    {
        _db = db;
        _settings = settings;
        _tokens = tokens;
        _templates = templates;
        _clock = clock;
        _logger = logger;
    }

    public async Task<TwoFactorChallenge?> BeginAsync(Guid userId, string email, string? recipientName, string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var config = await SecuritySettingsStore.ReadAsync(_settings, cancellationToken);
        if (!config.TwoFactorEnabled)
            return null;

        var now = _clock.UtcNow;
        var ip = NormalizeIp(ipAddress);
        if (ip is not null && await _db.TrustedLoginIps.AnyAsync(
                t => t.IpAddress == ip && (t.ValidUntilUtc == null || t.ValidUntilUtc > now), cancellationToken))
            return null;

        // A new login replaces any code still pending for this user.
        var pending = await _db.TwoFactorLoginCodes
            .Where(c => c.UserId == userId && c.ConsumedOnUtc == null && c.ExpiresOnUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var p in pending) p.ConsumedOnUtc = now;

        var code = RandomNumberGenerator.GetInt32(10000, 100000).ToString(CultureInfo.InvariantCulture);
        var challenge = new TwoFactorLoginCode
        {
            UserId = userId,
            IpAddress = ip,
            ExpiresOnUtc = now.Add(CodeLifetime),
        };
        challenge.CodeHash = Hash(challenge.Id, code);
        _db.TwoFactorLoginCodes.Add(challenge);
        await _db.SaveChangesAsync(cancellationToken);

        var sent = await _templates.SendAsync(TemplateKey, email, recipientName,
            new Dictionary<string, string>
            {
                ["customerName"] = string.IsNullOrWhiteSpace(recipientName) ? "there" : recipientName,
                ["code"] = code,
                ["expiryMinutes"] = ((int)CodeLifetime.TotalMinutes).ToString(CultureInfo.InvariantCulture),
                ["ipAddress"] = ip ?? "an unknown address",
            },
            cancellationToken);
        if (!sent)
        {
            _logger.LogError("Two-factor code email for user {UserId} was not sent (template {Template} missing or disabled).",
                userId, TemplateKey);
            throw new UnauthorizedException(
                "A login code could not be emailed to you. Ask an administrator to check the email settings.");
        }

        return new TwoFactorChallenge(challenge.Id, MaskEmail(email), challenge.ExpiresOnUtc);
    }

    public async Task<Guid> VerifyAsync(Guid challengeId, string code, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var challenge = await _db.TwoFactorLoginCodes.FirstOrDefaultAsync(c => c.Id == challengeId, cancellationToken);
        if (challenge is null || challenge.ConsumedOnUtc is not null || challenge.ExpiresOnUtc < now)
            throw new UnauthorizedException("This code has expired. Sign in again to get a new one.");

        if (!CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(Hash(challenge.Id, (code ?? string.Empty).Trim())),
                System.Text.Encoding.UTF8.GetBytes(challenge.CodeHash)))
        {
            challenge.FailedAttempts++;
            if (challenge.FailedAttempts >= MaxFailedAttempts)
                challenge.ConsumedOnUtc = now;
            await _db.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException(challenge.ConsumedOnUtc is null
                ? "Invalid authentication code."
                : "Too many wrong codes. Sign in again to get a new one.");
        }

        challenge.ConsumedOnUtc = now;

        if (challenge.IpAddress is { } ip)
        {
            var config = await SecuritySettingsStore.ReadAsync(_settings, cancellationToken);
            var stale = await _db.TrustedLoginIps
                .Where(t => t.IpAddress == ip && t.ValidUntilUtc != null && t.ValidUntilUtc <= now)
                .ToListAsync(cancellationToken);
            _db.TrustedLoginIps.RemoveRange(stale);
            _db.TrustedLoginIps.Add(new TrustedLoginIp
            {
                IpAddress = ip,
                ValidUntilUtc = now.AddDays(config.ValidDays),
                AuthenticatedUserId = challenge.UserId,
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return challenge.UserId;
    }

    private string Hash(Guid challengeId, string code) => _tokens.HashRefreshToken($"2fa:{challengeId:N}:{code}");

    /// <summary>Canonical form so "::ffff:10.0.0.1" and "10.0.0.1" match.</summary>
    public static string? NormalizeIp(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!IPAddress.TryParse(raw.Trim(), out var addr)) return raw.Trim();
        if (addr.IsIPv4MappedToIPv6) addr = addr.MapToIPv4();
        return addr.ToString();
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[0] + new string('*', Math.Min(at - 1, 6)) + email[at..];
    }
}
