namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Admin login two-factor by email (PHP <c>TwoFactorAuth</c>). When enabled, a staff login from an IP
/// that is not trusted gets a 5-digit code by email; entering it trusts that IP for the configured days.
/// </summary>
public interface ITwoFactorLoginService
{
    /// <summary>
    /// Returns null when no code is needed (2FA off, or the IP is trusted). Otherwise creates a code,
    /// emails it and returns the challenge the client must answer.
    /// </summary>
    Task<TwoFactorChallenge?> BeginAsync(Guid userId, string email, string? recipientName, string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks a code for a challenge. On success the challenge is consumed, the login IP becomes trusted
    /// and the user id is returned; on failure an <c>UnauthorizedException</c> is thrown.
    /// </summary>
    Task<Guid> VerifyAsync(Guid challengeId, string code, CancellationToken cancellationToken = default);
}

public record TwoFactorChallenge(Guid ChallengeId, string EmailHint, DateTime ExpiresAtUtc);
