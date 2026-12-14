using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Storefront;

/// <summary>Data Protection-backed <see cref="IFollowupLinkTokenService"/> (same approach as guest order links).</summary>
public class FollowupLinkTokenService : IFollowupLinkTokenService
{
    private const string Purpose = "VSky.Followup.Link.v1";

    private readonly ITimeLimitedDataProtector _protector;

    public FollowupLinkTokenService(IDataProtectionProvider provider)
        => _protector = provider.CreateProtector(Purpose).ToTimeLimitedDataProtector();

    public string Generate(string kind, Guid entityId, Guid? ruleId, TimeSpan lifetime)
        => _protector.Protect($"{kind}|{entityId:N}|{(ruleId is { } r ? r.ToString("N") : string.Empty)}", lifetime);

    public bool TryValidate(string? token, string kind, out Guid entityId, out Guid? ruleId)
    {
        entityId = Guid.Empty;
        ruleId = null;
        if (string.IsNullOrWhiteSpace(token))
            return false;
        try
        {
            var parts = _protector.Unprotect(token.Trim()).Split('|');
            if (parts.Length != 3 || parts[0] != kind || !Guid.TryParseExact(parts[1], "N", out entityId))
                return false;
            if (parts[2].Length > 0)
            {
                if (!Guid.TryParseExact(parts[2], "N", out var r)) return false;
                ruleId = r;
            }
            return true;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return false;
        }
    }
}
