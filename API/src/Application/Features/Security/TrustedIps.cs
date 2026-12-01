using System.Net;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Security;

/// <summary>A trusted IP row (PHP "Two Factor Authenticated IP Addresses").</summary>
public class TrustedIpDto
{
    public Guid Id { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public DateTime? ValidUntilUtc { get; set; }
    public bool IsExpired { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public record ListTrustedIpsQuery : IRequest<IReadOnlyList<TrustedIpDto>>;

public class ListTrustedIpsQueryHandler : IRequestHandler<ListTrustedIpsQuery, IReadOnlyList<TrustedIpDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public ListTrustedIpsQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<TrustedIpDto>> Handle(ListTrustedIpsQuery request, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var rows = await _db.TrustedLoginIps
            .AsNoTracking()
            .Select(t => new TrustedIpDto
            {
                Id = t.Id,
                IpAddress = t.IpAddress,
                UserId = t.AuthenticatedUserId,
                UserName = t.AuthenticatedUser == null
                    ? null
                    : t.AuthenticatedUser.Customer != null
                        ? (t.AuthenticatedUser.Customer.FirstName + " " + t.AuthenticatedUser.Customer.LastName).Trim()
                        : t.AuthenticatedUser.Username,
                UserEmail = t.AuthenticatedUser == null ? null : t.AuthenticatedUser.Email,
                ValidUntilUtc = t.ValidUntilUtc,
                IsExpired = t.ValidUntilUtc != null && t.ValidUntilUtc < now,
                Note = t.Note,
                CreatedOnUtc = t.CreatedOnUtc,
            })
            .ToListAsync(cancellationToken);

        // PHP sorted by the admin's last name; names are free text here, so sort by name then IP.
        return rows.OrderBy(r => r.UserName ?? "￿").ThenBy(r => r.IpAddress).ToList();
    }
}

/// <summary>Adds an IP by hand (e.g. the office) so staff there never get a code. ValidDays null = never expires.</summary>
public record AddTrustedIpCommand(string IpAddress, int? ValidDays, string? Note) : IRequest<TrustedIpDto>;

public class AddTrustedIpCommandValidator : AbstractValidator<AddTrustedIpCommand>
{
    public AddTrustedIpCommandValidator()
    {
        RuleFor(x => x.IpAddress).NotEmpty().MaximumLength(50)
            .Must(ip => IPAddress.TryParse(ip?.Trim(), out _)).WithMessage("Enter a valid IPv4 or IPv6 address.");
        RuleFor(x => x.ValidDays).InclusiveBetween(1, SecuritySettingsStore.MaxValidDays).When(x => x.ValidDays.HasValue);
        RuleFor(x => x.Note).MaximumLength(200);
    }
}

public class AddTrustedIpCommandHandler : IRequestHandler<AddTrustedIpCommand, TrustedIpDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public AddTrustedIpCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<TrustedIpDto> Handle(AddTrustedIpCommand request, CancellationToken cancellationToken)
    {
        var ip = IPAddress.Parse(request.IpAddress.Trim()).ToString();
        var row = new TrustedLoginIp
        {
            IpAddress = ip,
            ValidUntilUtc = request.ValidDays is { } d ? _clock.UtcNow.AddDays(d) : null,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
        };
        _db.TrustedLoginIps.Add(row);
        await _db.SaveChangesAsync(cancellationToken);

        return new TrustedIpDto
        {
            Id = row.Id,
            IpAddress = row.IpAddress,
            ValidUntilUtc = row.ValidUntilUtc,
            Note = row.Note,
            CreatedOnUtc = row.CreatedOnUtc,
        };
    }
}

public record DeleteTrustedIpCommand(Guid Id) : IRequest;

public class DeleteTrustedIpCommandHandler : IRequestHandler<DeleteTrustedIpCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteTrustedIpCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteTrustedIpCommand request, CancellationToken cancellationToken)
    {
        var row = await _db.TrustedLoginIps.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TrustedLoginIp), request.Id);
        _db.TrustedLoginIps.Remove(row);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
