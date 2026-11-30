using FluentValidation;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Tax;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.IntegrationCredentials;

// ============================ TaxJar =======================================

public class TaxJarCredentialDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsProduction { get; set; }
    public string? BaseUrl { get; set; }
    public string? SecretKey { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static TaxJarCredentialDto From(TaxJarCredential e) => new()
    {
        Id = e.Id, Name = e.Name, Active = e.Active, IsProduction = e.IsProduction,
        BaseUrl = e.BaseUrl, SecretKey = e.SecretKey,
        CreatedOnUtc = e.CreatedOnUtc, UpdatedOnUtc = e.UpdatedOnUtc,
    };
}

public record ListTaxJarCredentialsQuery : IRequest<IReadOnlyList<IntegrationCredentialListItemDto>>;

public class ListTaxJarCredentialsQueryHandler
    : IRequestHandler<ListTaxJarCredentialsQuery, IReadOnlyList<IntegrationCredentialListItemDto>>
{
    private readonly IApplicationDbContext _db;
    public ListTaxJarCredentialsQueryHandler(IApplicationDbContext db) => _db = db;
    public Task<IReadOnlyList<IntegrationCredentialListItemDto>> Handle(ListTaxJarCredentialsQuery request, CancellationToken ct)
        => IntegrationCredentialSupport.ListAsync(_db.TaxJarCredentials, ct, c => c.BaseUrl);
}

public record GetTaxJarCredentialQuery(Guid Id) : IRequest<TaxJarCredentialDto>;

public class GetTaxJarCredentialQueryHandler : IRequestHandler<GetTaxJarCredentialQuery, TaxJarCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public GetTaxJarCredentialQueryHandler(IApplicationDbContext db) => _db = db;
    public async Task<TaxJarCredentialDto> Handle(GetTaxJarCredentialQuery request, CancellationToken ct)
        => TaxJarCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.TaxJarCredentials, request.Id, ct));
}

public record SaveTaxJarCredentialCommand(
    Guid? Id, string Name, bool Active, bool IsProduction,
    string? BaseUrl, string? SecretKey) : IRequest<TaxJarCredentialDto>;

public class SaveTaxJarCredentialCommandValidator : AbstractValidator<SaveTaxJarCredentialCommand>
{
    public SaveTaxJarCredentialCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BaseUrl).NotEmpty().MaximumLength(500)
            .Must(IntegrationCredentialSupport.BeAnAbsoluteHttpUrl)
            .WithMessage("Base URL must be an absolute http(s) URL, e.g. https://api.sandbox.taxjar.com");
        RuleFor(x => x.SecretKey).NotEmpty();
    }
}

public class SaveTaxJarCredentialCommandHandler : IRequestHandler<SaveTaxJarCredentialCommand, TaxJarCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveTaxJarCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public async Task<TaxJarCredentialDto> Handle(SaveTaxJarCredentialCommand request, CancellationToken ct)
    {
        var e = await IntegrationCredentialSupport.UpsertAsync(_db.TaxJarCredentials, request.Id, request.Name, request.Active, request.IsProduction, ct);
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl);
        e.SecretKey = IntegrationCredentialSupport.Norm(request.SecretKey);
        await _db.SaveChangesAsync(ct);
        return TaxJarCredentialDto.From(e);
    }
}

public record DeleteTaxJarCredentialCommand(Guid Id) : IRequest;

public class DeleteTaxJarCredentialCommandHandler : IRequestHandler<DeleteTaxJarCredentialCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteTaxJarCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public Task Handle(DeleteTaxJarCredentialCommand request, CancellationToken ct)
        => IntegrationCredentialSupport.DeleteAsync(_db.TaxJarCredentials, _db, request.Id, ct);
}

// ============================ Stripe Tax ===================================

public class StripeTaxCredentialDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsProduction { get; set; }
    public string? BaseUrl { get; set; }
    public string? PublishableKey { get; set; }
    public string? SecretKey { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static StripeTaxCredentialDto From(StripeTaxCredential e) => new()
    {
        Id = e.Id, Name = e.Name, Active = e.Active, IsProduction = e.IsProduction,
        BaseUrl = e.BaseUrl, PublishableKey = e.PublishableKey, SecretKey = e.SecretKey,
        CreatedOnUtc = e.CreatedOnUtc, UpdatedOnUtc = e.UpdatedOnUtc,
    };
}

public record ListStripeTaxCredentialsQuery : IRequest<IReadOnlyList<IntegrationCredentialListItemDto>>;

public class ListStripeTaxCredentialsQueryHandler
    : IRequestHandler<ListStripeTaxCredentialsQuery, IReadOnlyList<IntegrationCredentialListItemDto>>
{
    private readonly IApplicationDbContext _db;
    public ListStripeTaxCredentialsQueryHandler(IApplicationDbContext db) => _db = db;
    public Task<IReadOnlyList<IntegrationCredentialListItemDto>> Handle(ListStripeTaxCredentialsQuery request, CancellationToken ct)
        => IntegrationCredentialSupport.ListAsync(_db.StripeTaxCredentials, ct, c => c.BaseUrl);
}

public record GetStripeTaxCredentialQuery(Guid Id) : IRequest<StripeTaxCredentialDto>;

public class GetStripeTaxCredentialQueryHandler : IRequestHandler<GetStripeTaxCredentialQuery, StripeTaxCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public GetStripeTaxCredentialQueryHandler(IApplicationDbContext db) => _db = db;
    public async Task<StripeTaxCredentialDto> Handle(GetStripeTaxCredentialQuery request, CancellationToken ct)
        => StripeTaxCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.StripeTaxCredentials, request.Id, ct));
}

public record SaveStripeTaxCredentialCommand(
    Guid? Id, string Name, bool Active, bool IsProduction,
    string? BaseUrl, string? PublishableKey, string? SecretKey) : IRequest<StripeTaxCredentialDto>;

public class SaveStripeTaxCredentialCommandValidator : AbstractValidator<SaveStripeTaxCredentialCommand>
{
    public SaveStripeTaxCredentialCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BaseUrl).NotEmpty().MaximumLength(500)
            .Must(IntegrationCredentialSupport.BeAnAbsoluteHttpUrl)
            .WithMessage("Base URL must be an absolute http(s) URL, e.g. https://api.stripe.com");
        RuleFor(x => x.SecretKey).NotEmpty();
    }
}

public class SaveStripeTaxCredentialCommandHandler : IRequestHandler<SaveStripeTaxCredentialCommand, StripeTaxCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveStripeTaxCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public async Task<StripeTaxCredentialDto> Handle(SaveStripeTaxCredentialCommand request, CancellationToken ct)
    {
        var e = await IntegrationCredentialSupport.UpsertAsync(_db.StripeTaxCredentials, request.Id, request.Name, request.Active, request.IsProduction, ct);
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl);
        e.PublishableKey = IntegrationCredentialSupport.Norm(request.PublishableKey);
        e.SecretKey = IntegrationCredentialSupport.Norm(request.SecretKey);
        await _db.SaveChangesAsync(ct);
        return StripeTaxCredentialDto.From(e);
    }
}

public record DeleteStripeTaxCredentialCommand(Guid Id) : IRequest;

public class DeleteStripeTaxCredentialCommandHandler : IRequestHandler<DeleteStripeTaxCredentialCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteStripeTaxCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public Task Handle(DeleteStripeTaxCredentialCommand request, CancellationToken ct)
        => IntegrationCredentialSupport.DeleteAsync(_db.StripeTaxCredentials, _db, request.Id, ct);
}

// ============================ Avalara ======================================
// AvaTax v2 account used for checkout address verification (docs/shipstation-verification-requirements.md AV-21).

public class AvalaraCredentialDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsProduction { get; set; }
    public string? BaseUrl { get; set; }
    public string? AccountId { get; set; }
    /// <summary>Masked only: the licence key is write-only and never returned.</summary>
    public string? LicenseKeyMasked { get; set; }
    public string? CompanyCode { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static AvalaraCredentialDto From(AvalaraCredential e) => new()
    {
        Id = e.Id, Name = e.Name, Active = e.Active, IsProduction = e.IsProduction,
        BaseUrl = e.BaseUrl, AccountId = e.AccountId, LicenseKeyMasked = AuthorizeNetCredentialDto.Mask(e.LicenseKey), CompanyCode = e.CompanyCode,
        CreatedOnUtc = e.CreatedOnUtc, UpdatedOnUtc = e.UpdatedOnUtc,
    };
}

public record ListAvalaraCredentialsQuery : IRequest<IReadOnlyList<IntegrationCredentialListItemDto>>;

public class ListAvalaraCredentialsQueryHandler
    : IRequestHandler<ListAvalaraCredentialsQuery, IReadOnlyList<IntegrationCredentialListItemDto>>
{
    private readonly IApplicationDbContext _db;
    public ListAvalaraCredentialsQueryHandler(IApplicationDbContext db) => _db = db;
    public Task<IReadOnlyList<IntegrationCredentialListItemDto>> Handle(ListAvalaraCredentialsQuery request, CancellationToken ct)
        => IntegrationCredentialSupport.ListAsync(_db.AvalaraCredentials, ct, c => c.BaseUrl);
}

public record GetAvalaraCredentialQuery(Guid Id) : IRequest<AvalaraCredentialDto>;

public class GetAvalaraCredentialQueryHandler : IRequestHandler<GetAvalaraCredentialQuery, AvalaraCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public GetAvalaraCredentialQueryHandler(IApplicationDbContext db) => _db = db;
    public async Task<AvalaraCredentialDto> Handle(GetAvalaraCredentialQuery request, CancellationToken ct)
        => AvalaraCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.AvalaraCredentials, request.Id, ct));
}

/// <summary>
/// Saves one Avalara account; the site-wide Avalara settings belong to Tax → Avalara. A blank licence key on an edit
/// keeps the key on file, and the environment follows the Service URL (IsProduction in the request is ignored).
/// </summary>
public record SaveAvalaraCredentialCommand(
    Guid? Id, string Name, bool Active, bool IsProduction,
    string? BaseUrl, string? AccountId, string? LicenseKey, string? CompanyCode)
    : IRequest<AvalaraCredentialDto>;

public class SaveAvalaraCredentialCommandValidator : AbstractValidator<SaveAvalaraCredentialCommand>
{
    public SaveAvalaraCredentialCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BaseUrl).NotEmpty().MaximumLength(500)
            .Must(IntegrationCredentialSupport.BeAnAbsoluteHttpUrl)
            .WithMessage("Service URL must be an absolute http(s) URL, e.g. https://sandbox-rest.avatax.com");
        RuleFor(x => x.AccountId).NotEmpty().MaximumLength(100);
        // Write-only: required when creating; on an edit a blank value keeps the stored key.
        RuleFor(x => x.LicenseKey).NotEmpty().When(x => x.Id is null).WithMessage("License Key is required.");
        RuleFor(x => x.LicenseKey).MaximumLength(500);
        // PHP AvalaraSettingsRequest: the company code is required too.
        RuleFor(x => x.CompanyCode).NotEmpty().MaximumLength(100);
    }
}

public class SaveAvalaraCredentialCommandHandler : IRequestHandler<SaveAvalaraCredentialCommand, AvalaraCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveAvalaraCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public async Task<AvalaraCredentialDto> Handle(SaveAvalaraCredentialCommand request, CancellationToken ct)
    {
        var url = IntegrationCredentialSupport.Norm(request.BaseUrl)?.TrimEnd('/');
        var e = await IntegrationCredentialSupport.UpsertAsync(
            _db.AvalaraCredentials, request.Id, request.Name, request.Active, AvalaraAccountDto.IsProductionUrl(url), ct);

        var licenseKey = IntegrationCredentialSupport.Norm(request.LicenseKey);
        if (licenseKey is null && string.IsNullOrWhiteSpace(e.LicenseKey))
            throw new Common.Exceptions.ValidationException(new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(request.LicenseKey), "License Key is required."),
            });

        e.BaseUrl = url;
        e.AccountId = IntegrationCredentialSupport.Norm(request.AccountId);
        if (licenseKey is not null) e.LicenseKey = licenseKey;
        e.CompanyCode = IntegrationCredentialSupport.Norm(request.CompanyCode);
        await _db.SaveChangesAsync(ct);
        return AvalaraCredentialDto.From(e);
    }
}

/// <summary>Pings AvaTax with one saved row (PHP "Test Avalara Settings"), active or not.</summary>
public record TestAvalaraCredentialCommand(Guid Id) : IRequest<GatewayTestResult>;

public class TestAvalaraCredentialCommandHandler : IRequestHandler<TestAvalaraCredentialCommand, GatewayTestResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IAvalaraTaxConnection _avalara;
    public TestAvalaraCredentialCommandHandler(IApplicationDbContext db, IAvalaraTaxConnection avalara)
    {
        _db = db;
        _avalara = avalara;
    }

    public async Task<GatewayTestResult> Handle(TestAvalaraCredentialCommand request, CancellationToken ct)
    {
        var row = await IntegrationCredentialSupport.GetAsync(_db.AvalaraCredentials, request.Id, ct);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = await _avalara.TestConnectionAsync(ct, row.Id);
        return new GatewayTestResult { Connected = result.Success, Message = result.Message, Environment = row.IsProduction ? "Production" : "Sandbox", ElapsedMs = watch.ElapsedMilliseconds };
    }
}

public record DeleteAvalaraCredentialCommand(Guid Id) : IRequest;

public class DeleteAvalaraCredentialCommandHandler : IRequestHandler<DeleteAvalaraCredentialCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteAvalaraCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public Task Handle(DeleteAvalaraCredentialCommand request, CancellationToken ct)
        => IntegrationCredentialSupport.DeleteAsync(_db.AvalaraCredentials, _db, request.Id, ct);
}
