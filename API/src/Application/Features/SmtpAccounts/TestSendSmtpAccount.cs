using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;

namespace HKPartsEcommerce.Application.Features.SmtpAccounts;

/// <summary>Sends a test email through a stored SMTP account (AC-TEN test-send).</summary>
public record TestSendSmtpAccountCommand(Guid Id, string ToEmail) : IRequest<ConnectivityTestResult>;

public class TestSendSmtpAccountCommandValidator : AbstractValidator<TestSendSmtpAccountCommand>
{
    public TestSendSmtpAccountCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ToEmail).NotEmpty().EmailAddress();
    }
}

public class TestSendSmtpAccountCommandHandler : IRequestHandler<TestSendSmtpAccountCommand, ConnectivityTestResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICredentialVault _vault;
    private readonly ISmtpTester _tester;

    public TestSendSmtpAccountCommandHandler(IApplicationDbContext db, ICredentialVault vault, ISmtpTester tester)
    {
        _db = db;
        _vault = vault;
        _tester = tester;
    }

    public async Task<ConnectivityTestResult> Handle(TestSendSmtpAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.SmtpAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("SmtpAccount", request.Id);

        var password = string.IsNullOrEmpty(account.EncryptedPassword) ? null : _vault.Decrypt(account.EncryptedPassword);

        // A password saved under another machine's / deployment's Data Protection key decrypts to null here.
        // Logging in with a blank password makes Office 365 answer a misleading "535 5.7.139", so say what
        // is actually wrong instead.
        if (!string.IsNullOrEmpty(account.EncryptedPassword) && password is null)
            return new ConnectivityTestResult(false,
                $"SMTP test failed: the saved password for this account can't be decrypted on this server " +
                $"({Environment.MachineName}). It was saved by a different installation (another PC or a " +
                $"deployment with a different encryption key). Edit the account, re-enter the password and save, " +
                $"then test again.",
                DateTime.UtcNow);

        return await _tester.TestSendAsync(new SmtpTestRequest
        {
            Host = account.Host,
            Port = account.Port,
            Username = account.Username,
            Password = password,
            FromName = account.FromName,
            FromEmail = account.FromEmail,
            EncryptionMode = account.EncryptionMode,
            AuthMethod = account.AuthMethod,
            ToEmail = request.ToEmail,
        }, cancellationToken);
    }
}
