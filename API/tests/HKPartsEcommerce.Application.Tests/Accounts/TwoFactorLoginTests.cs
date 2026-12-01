using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Authentication;
using HKPartsEcommerce.Application.Features.Security;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Infrastructure.Persistence;
using HKPartsEcommerce.Infrastructure.Security;
using HKPartsEcommerce.Infrastructure.Settings;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Accounts;

/// <summary>Security module: staff login two-factor by email + trusted IPs (PHP TwoFactorAuth).</summary>
public class TwoFactorLoginTests : CatalogTestBase
{
    private const string Ip = "203.0.113.7";
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeJwtTokenService _tokens = new();
    private readonly FakeEmailTemplateSender _email = new();
    private readonly FixedClock _clock = new(DateTime.UtcNow);
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    private sealed class IpUser : ICurrentUserService
    {
        public IpUser(string? ip) => IpAddress = ip;
        public Guid? UserId => null;
        public string? Email => null;
        public IReadOnlyCollection<string> Roles => Array.Empty<string>();
        public bool IsInRole(string role) => false;
        public bool IsAuthenticated => false;
        public string? CorrelationId => null;
        public string? IpAddress { get; }
    }

    private void SeedStaff(AppDbContext db, string email, bool staff = true)
    {
        var user = new User
        {
            Username = email,
            Email = email,
            PasswordHash = _hasher.Hash("Secret1!"),
            EmailVerified = true,
            IsActive = true,
        };
        if (staff)
        {
            var role = new Role { Name = "Staff2fa" + Guid.NewGuid().ToString("N")[..8] };
            role.NormalizedName = role.Name.ToUpperInvariant();
            user.UserRoles.Add(new UserRole { Role = role, AssignedOnUtc = _clock.UtcNow });
        }
        db.Users.Add(user);
        db.SaveChanges();
    }

    private (LoginCommandHandler login, VerifyTwoFactorCommandHandler verify, SettingsService settings) Build(AppDbContext db, string? ip)
    {
        var current = new IpUser(ip);
        var settings = new SettingsService(db, _cache, current, _clock);
        var twoFactor = new TwoFactorLoginService(db, settings, _tokens, _email, _clock, NullLogger<TwoFactorLoginService>.Instance);
        return (new LoginCommandHandler(db, _hasher, _tokens, _clock, current, twoFactor),
            new VerifyTwoFactorCommandHandler(db, _tokens, _clock, current, twoFactor),
            settings);
    }

    [Fact]
    public async Task Disabled_by_default_issues_tokens()
    {
        using var db = NewContext();
        SeedStaff(db, "off@test.com");
        var (login, _, _) = Build(db, Ip);

        var res = await login.Handle(new LoginCommand("off@test.com", "Secret1!"), default);

        Assert.False(res.TwoFactorRequired);
        Assert.Equal("access-token", res.AccessToken);
        Assert.Equal(0, _email.SentCount);
    }

    [Fact]
    public async Task Untrusted_ip_gets_code_then_verified_ip_is_trusted()
    {
        using var db = NewContext();
        SeedStaff(db, "on@test.com");
        var (login, verify, settings) = Build(db, Ip);
        await new UpdateSecuritySettingsCommandHandler(settings).Handle(new UpdateSecuritySettingsCommand(true, 30), default);

        var first = await login.Handle(new LoginCommand("on@test.com", "Secret1!"), default);
        Assert.True(first.TwoFactorRequired);
        Assert.Equal(string.Empty, first.AccessToken);
        Assert.Equal(TwoFactorLoginService.TemplateKey, _email.LastTemplateKey);
        var code = _email.LastVariables!["code"];
        Assert.Equal(5, code.Length);

        var wrong = code == "11111" ? "22222" : "11111";
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            verify.Handle(new VerifyTwoFactorCommand(first.TwoFactorChallengeId!.Value, wrong), default));

        var ok = await verify.Handle(new VerifyTwoFactorCommand(first.TwoFactorChallengeId!.Value, code), default);
        Assert.Equal("access-token", ok.AccessToken);

        var trusted = await db.TrustedLoginIps.SingleAsync(t => t.IpAddress == Ip);
        Assert.Equal(_clock.UtcNow.AddDays(30), trusted.ValidUntilUtc);

        // Code is single use; the same IP now logs straight in.
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            verify.Handle(new VerifyTwoFactorCommand(first.TwoFactorChallengeId!.Value, code), default));
        var again = await login.Handle(new LoginCommand("on@test.com", "Secret1!"), default);
        Assert.False(again.TwoFactorRequired);
    }

    [Fact]
    public async Task Five_wrong_codes_burn_the_challenge_and_customers_are_exempt()
    {
        using var db = NewContext();
        SeedStaff(db, "burn@test.com");
        SeedStaff(db, "shopper@test.com", staff: false);
        var (login, verify, settings) = Build(db, "::ffff:198.51.100.4");
        await new UpdateSecuritySettingsCommandHandler(settings).Handle(new UpdateSecuritySettingsCommand(true, 365), default);

        var shopper = await login.Handle(new LoginCommand("shopper@test.com", "Secret1!"), default);
        Assert.False(shopper.TwoFactorRequired);

        var challenge = await login.Handle(new LoginCommand("burn@test.com", "Secret1!"), default);
        var code = _email.LastVariables!["code"];
        Assert.Equal("198.51.100.4", _email.LastVariables!["ipAddress"]);
        var wrong = code == "11111" ? "22222" : "11111";
        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                verify.Handle(new VerifyTwoFactorCommand(challenge.TwoFactorChallengeId!.Value, wrong), default));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            verify.Handle(new VerifyTwoFactorCommand(challenge.TwoFactorChallengeId!.Value, code), default));
    }
}
