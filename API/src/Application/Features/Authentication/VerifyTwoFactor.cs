using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Authentication;

/// <summary>
/// Second login step (PHP <c>auth/validate</c>): checks the emailed code for a challenge from
/// <see cref="LoginCommand"/>, trusts the login IP, and issues tokens.
/// </summary>
public record VerifyTwoFactorCommand(Guid ChallengeId, string Code) : IRequest<AuthResponse>;

public class VerifyTwoFactorCommandValidator : AbstractValidator<VerifyTwoFactorCommand>
{
    public VerifyTwoFactorCommandValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

public class VerifyTwoFactorCommandHandler : IRequestHandler<VerifyTwoFactorCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtTokenService _tokens;
    private readonly IDateTimeProvider _clock;
    private readonly ICurrentUserService _current;
    private readonly ITwoFactorLoginService _twoFactor;

    public VerifyTwoFactorCommandHandler(IApplicationDbContext db, IJwtTokenService tokens, IDateTimeProvider clock,
        ICurrentUserService current, ITwoFactorLoginService twoFactor)
    {
        _db = db;
        _tokens = tokens;
        _clock = clock;
        _current = current;
        _twoFactor = twoFactor;
    }

    public async Task<AuthResponse> Handle(VerifyTwoFactorCommand request, CancellationToken cancellationToken)
    {
        var userId = await _twoFactor.VerifyAsync(request.ChallengeId, request.Code, cancellationToken);

        var user = await _db.Users
            .Include(u => u.Customer)
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new UnauthorizedException("This account is no longer active.");

        var (roles, modules) = AccessScope.From(user.UserRoles);
        return await LoginSession.IssueAsync(_db, _tokens, _clock, _current, user, roles, modules, cancellationToken);
    }
}
