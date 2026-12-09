using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Authentication;

/// <summary>Authenticates a user and issues an access + refresh token pair.</summary>
public record LoginCommand(string Email, string Password) : IRequest<AuthResponse>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _tokens;
    private readonly IDateTimeProvider _clock;
    private readonly ICurrentUserService _current;
    private readonly ITwoFactorLoginService _twoFactor;

    public LoginCommandHandler(
        IApplicationDbContext db,
        IPasswordHasher hasher,
        IJwtTokenService tokens,
        IDateTimeProvider clock,
        ICurrentUserService current,
        ITwoFactorLoginService twoFactor)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _clock = clock;
        _current = current;
        _twoFactor = twoFactor;
    }

    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // Normalise the submitted email the same way CustomerLogin does. Without this, an autofilled
        // or pasted address carrying stray whitespace misses the lookup and is reported as bad
        // credentials — indistinguishable, to the buyer, from a wrong password.
        var email = request.Email.Trim();

        var user = await _db.Users
            .Include(u => u.Customer)
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email && u.IsActive, cancellationToken);

        // Generic message + password verification even on miss to avoid revealing which failed.
        if (user is null || !_hasher.Verify(user.PasswordHash, request.Password))
            throw new UnauthorizedException("Invalid email or password.");

        // Accounts migrated from PHP carry bcrypt hashes: upgrade to PBKDF2 now that we have the password.
        if (_hasher.NeedsRehash(user.PasswordHash))
            user.PasswordHash = _hasher.Hash(request.Password);

        var (roles, modules) = AccessScope.From(user.UserRoles);

        // Unified login (WO-112): a pure customer (Customer profile, no role other than "Customer") must verify
        // their email before signing in (AC-CUS-001.3). Every storefront sign-up path assigns the Customer role,
        // so checking for "no roles" let unverified customers straight in — and a guest-created account then
        // never had its guest orders linked, since that happens on verification (U-71). Staff/admin accounts
        // carry other roles and stay exempt (they may be created unverified), so no admin is locked out.
        var isStaff = roles.Any(r => !string.Equals(r, nameof(Domain.Enums.RoleType.Customer), StringComparison.OrdinalIgnoreCase));
        if (!user.EmailVerified && user.Customer is not null && !isStaff)
            throw new UnauthorizedException("Please verify your email address before signing in.");

        // Security two-factor (PHP firewall): staff from an untrusted IP must enter an emailed code first.
        if (isStaff)
        {
            var fullName = user.Customer is null ? null : $"{user.Customer.FirstName} {user.Customer.LastName}".Trim();
            var challenge = await _twoFactor.BeginAsync(user.Id, user.Email,
                string.IsNullOrWhiteSpace(fullName) ? null : fullName, _current.IpAddress, cancellationToken);
            if (challenge is not null)
            {
                return new AuthResponse
                {
                    TwoFactorRequired = true,
                    TwoFactorChallengeId = challenge.ChallengeId,
                    TwoFactorEmailHint = challenge.EmailHint,
                    TwoFactorExpiresAtUtc = challenge.ExpiresAtUtc,
                };
            }
        }

        return await LoginSession.IssueAsync(_db, _tokens, _clock, _current, user, roles, modules, cancellationToken);
    }
}

/// <summary>Stamps the login and issues an access + refresh token pair (shared by login and two-factor verify).</summary>
public static class LoginSession
{
    public static async Task<AuthResponse> IssueAsync(
        IApplicationDbContext db,
        IJwtTokenService tokens,
        IDateTimeProvider clock,
        ICurrentUserService current,
        User user,
        List<string> roles,
        List<string> modules,
        CancellationToken cancellationToken)
    {
        user.LastLoginOnUtc = clock.UtcNow;

        var (accessToken, expiresAt) = tokens.CreateAccessToken(user, roles, modules);
        var refreshToken = tokens.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.HashRefreshToken(refreshToken),
            CreatedOnUtc = clock.UtcNow,
            ExpiresOnUtc = clock.UtcNow.AddDays(tokens.RefreshTokenDays),
            CreatedByIp = current.IpAddress,
        });
        await db.SaveChangesAsync(cancellationToken);

        return AuthResponseFactory.Create(user, roles, modules, accessToken, expiresAt, refreshToken);
    }
}
