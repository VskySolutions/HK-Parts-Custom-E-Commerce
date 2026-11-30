using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Tax;

/// <summary>
/// The active Avalara account, shown read-only on Tax → Avalara. Accounts are edited only under Integrations → Avalara
/// (<see cref="SaveAvalaraCredentialCommand"/>). The licence key is never returned.
/// </summary>
public class AvalaraAccountDto
{
    public Guid? Id { get; set; }
    public string? ServiceUrl { get; set; }
    public string? AccountNumber { get; set; }
    public string? CompanyCode { get; set; }
    public bool HasLicenseKey { get; set; }
    public bool IsProduction { get; set; }

    public static AvalaraAccountDto From(AvalaraCredential? e) => e is null ? new() : new()
    {
        Id = e.Id,
        ServiceUrl = e.BaseUrl,
        AccountNumber = e.AccountId,
        CompanyCode = e.CompanyCode,
        HasLicenseKey = !string.IsNullOrWhiteSpace(e.LicenseKey),
        IsProduction = e.IsProduction,
    };

    /// <summary>Avalara's live host is rest.avatax.com; anything else (sandbox-rest.avatax.com, a proxy) counts as test.</summary>
    internal static bool IsProductionUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && uri.Host.Equals("rest.avatax.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>The row the runtime uses: the most recently updated active credential.</summary>
    internal static Task<AvalaraCredential?> LoadActiveAsync(IApplicationDbContext db, bool tracking, CancellationToken ct)
    {
        IQueryable<AvalaraCredential> q = db.AvalaraCredentials;
        if (!tracking) q = q.AsNoTracking();
        return q.Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc).FirstOrDefaultAsync(ct);
    }
}

public record GetAvalaraAccountQuery : IRequest<AvalaraAccountDto>;

public class GetAvalaraAccountQueryHandler : IRequestHandler<GetAvalaraAccountQuery, AvalaraAccountDto>
{
    private readonly IApplicationDbContext _db;
    public GetAvalaraAccountQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<AvalaraAccountDto> Handle(GetAvalaraAccountQuery request, CancellationToken ct)
        => AvalaraAccountDto.From(await AvalaraAccountDto.LoadActiveAsync(_db, tracking: false, ct));
}
