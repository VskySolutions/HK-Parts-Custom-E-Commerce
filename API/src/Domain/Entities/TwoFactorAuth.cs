using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// An IP address that passed admin two-factor authentication (PHP <c>two_factor_ip_address</c>).
/// Any staff login from this IP skips the emailed code until <see cref="ValidUntilUtc"/>;
/// null = never expires (PHP <c>valid_until_ts = 0</c>, used for IPs added by hand).
/// </summary>
public class TrustedLoginIp : AuditableEntity
{
    public string IpAddress { get; set; } = string.Empty;
    public DateTime? ValidUntilUtc { get; set; }

    /// <summary>The admin who entered the code (null when the IP was added by hand).</summary>
    public Guid? AuthenticatedUserId { get; set; }
    public User? AuthenticatedUser { get; set; }

    public string? Note { get; set; }
}

/// <summary>
/// A one-time emailed login code (PHP <c>two_factor_auth_codes</c>). The code is stored hashed and is
/// bound to this challenge; it expires after 25 minutes or 5 wrong attempts.
/// </summary>
public class TwoFactorLoginCode : AuditableEntity
{
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime? ConsumedOnUtc { get; set; }
    public int FailedAttempts { get; set; }
}
