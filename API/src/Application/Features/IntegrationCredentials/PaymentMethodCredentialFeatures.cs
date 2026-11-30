using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.IntegrationCredentials;

// PHP payment methods PO, Affirm, Hosted PCI, FortisPay and CardPointe. They share the method settings (display name,
// sort, min / max amount, groups, default status, transaction type), so those live in one set of base types here.

/// <summary>Finds the active row of the methods that share <see cref="PaymentMethodCredentialBase"/>.</summary>
public static class PaymentMethodCredentials
{
    public static readonly PaymentMethodType[] Methods =
    {
        PaymentMethodType.PurchaseOrder, PaymentMethodType.Affirm, PaymentMethodType.HostedPci,
        PaymentMethodType.FortisPay, PaymentMethodType.CardPointe,
    };

    /// <summary>The method's active row (null for the other methods, or when none is active).</summary>
    public static async Task<PaymentMethodCredentialBase?> ActiveAsync(IApplicationDbContext db, PaymentMethodType method, CancellationToken ct)
        => method switch
        {
            PaymentMethodType.PurchaseOrder => await Active(db.PurchaseOrderCredentials).FirstOrDefaultAsync(ct),
            PaymentMethodType.Affirm => await Active(db.AffirmCredentials).FirstOrDefaultAsync(ct),
            PaymentMethodType.HostedPci => await Active(db.HostedPciCredentials).FirstOrDefaultAsync(ct),
            PaymentMethodType.FortisPay => await Active(db.FortisPayCredentials).FirstOrDefaultAsync(ct),
            PaymentMethodType.CardPointe => await Active(db.CardPointeCredentials).FirstOrDefaultAsync(ct),
            _ => null,
        };

    private static IQueryable<T> Active<T>(DbSet<T> set) where T : PaymentMethodCredentialBase
        => set.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc);

    /// <summary>A secret that is write-only: blank keeps the stored one, and one must end up stored.</summary>
    internal static string KeepSecret(string? sent, string? stored, string field, string label)
        => IntegrationCredentialSupport.Norm(sent) ?? IntegrationCredentialSupport.Norm(stored)
           ?? throw new Common.Exceptions.ValidationException(new[]
           {
               new FluentValidation.Results.ValidationFailure(field, $"{label} is required."),
           });
}

/// <summary>The method settings as sent by the admin form.</summary>
public abstract record PaymentMethodCredentialFields
{
    public Guid? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool Active { get; init; }
    public bool IsProduction { get; init; }
    public string? DisplayName { get; init; }
    public string? TransactionType { get; init; }
    public decimal? MinOrderAmount { get; init; }
    public decimal? MaxOrderAmount { get; init; }
    public List<Guid>? AllowedCustomerGroupIds { get; init; }
    public string? DefaultOrderStatus { get; init; }
    public int? SortOrder { get; init; }
    public decimal? TransactionFeePercent { get; init; }

    internal async Task<T> UpsertAsync<T>(DbSet<T> set, CancellationToken ct) where T : PaymentMethodCredentialBase, new()
    {
        var e = await IntegrationCredentialSupport.UpsertAsync(set, Id, Name, Active, IsProduction, ct);
        e.DisplayName = IntegrationCredentialSupport.Norm(DisplayName);
        e.TransactionType = IntegrationCredentialSupport.Norm(TransactionType) ?? "AuthCapture";
        e.MinOrderAmount = MinOrderAmount;
        e.MaxOrderAmount = MaxOrderAmount;
        e.AllowedCustomerGroupIds = StripeCardTypes.Join(AllowedCustomerGroupIds?.Where(g => g != Guid.Empty).Select(g => g.ToString()));
        e.DefaultOrderStatus = IntegrationCredentialSupport.Norm(DefaultOrderStatus) ?? "Pending";
        e.SortOrder = SortOrder ?? 0;
        e.TransactionFeePercent = TransactionFeePercent;
        return e;
    }
}

public abstract class PaymentMethodFieldsValidator<T> : AbstractValidator<T> where T : PaymentMethodCredentialFields
{
    protected PaymentMethodFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DisplayName).MaximumLength(100);
        RuleFor(x => x.TransactionType)
            .Must(t => string.IsNullOrWhiteSpace(t) || StripeCardTypes.TransactionTypes.Contains(t.Trim()))
            .WithMessage("Transaction type must be AuthCapture or AuthOnly.");
        RuleFor(x => x.MinOrderAmount).GreaterThanOrEqualTo(0).When(x => x.MinOrderAmount.HasValue);
        RuleFor(x => x.MaxOrderAmount).GreaterThanOrEqualTo(0).When(x => x.MaxOrderAmount.HasValue);
        RuleFor(x => x.MaxOrderAmount)
            .GreaterThanOrEqualTo(x => x.MinOrderAmount!.Value)
            .When(x => x.MinOrderAmount.HasValue && x.MaxOrderAmount.HasValue)
            .WithMessage("Maximum order amount must be at least the minimum.");
        RuleFor(x => x.DefaultOrderStatus)
            .Must(s => string.IsNullOrWhiteSpace(s) || StripeCardTypes.OrderStatuses.Contains(s.Trim()))
            .WithMessage(StripeCardTypes.OrderStatusesMessage);
        RuleFor(x => x.SortOrder).InclusiveBetween(-1000, 1000).When(x => x.SortOrder.HasValue);
        RuleFor(x => x.TransactionFeePercent).InclusiveBetween(0m, 100m).When(x => x.TransactionFeePercent.HasValue);
    }

    /// <summary>The API host receives the account's keys, so it must be HTTPS.</summary>
    protected static bool HttpsOrEmpty(string? url)
        => string.IsNullOrWhiteSpace(url)
           || (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps);
}

public abstract class PaymentMethodCredentialDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsProduction { get; set; }
    public string? DisplayName { get; set; }
    public string TransactionType { get; set; } = "AuthCapture";
    public decimal? MinOrderAmount { get; set; }
    public decimal? MaxOrderAmount { get; set; }
    public List<Guid> AllowedCustomerGroupIds { get; set; } = new();
    public string DefaultOrderStatus { get; set; } = "Pending";
    public int SortOrder { get; set; }
    public decimal? TransactionFeePercent { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    protected void Fill(PaymentMethodCredentialBase e)
    {
        Id = e.Id;
        Name = e.Name;
        Active = e.Active;
        IsProduction = e.IsProduction;
        DisplayName = e.DisplayName;
        TransactionType = e.TransactionType ?? "AuthCapture";
        MinOrderAmount = e.MinOrderAmount;
        MaxOrderAmount = e.MaxOrderAmount;
        AllowedCustomerGroupIds = StripeCardTypes.Split(e.AllowedCustomerGroupIds)
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList();
        DefaultOrderStatus = e.DefaultOrderStatus ?? "Pending";
        SortOrder = e.SortOrder;
        TransactionFeePercent = e.TransactionFeePercent;
        CreatedOnUtc = e.CreatedOnUtc;
        UpdatedOnUtc = e.UpdatedOnUtc;
    }
}

// ============================ Purchase order ===============================

public class PurchaseOrderCredentialDto : PaymentMethodCredentialDto
{
    public static PurchaseOrderCredentialDto From(PurchaseOrderCredential e)
    {
        var dto = new PurchaseOrderCredentialDto();
        dto.Fill(e);
        return dto;
    }
}

public record SavePurchaseOrderCredentialCommand : PaymentMethodCredentialFields, IRequest<PurchaseOrderCredentialDto>;

public class SavePurchaseOrderCredentialCommandValidator : PaymentMethodFieldsValidator<SavePurchaseOrderCredentialCommand>
{
}

public class SavePurchaseOrderCredentialCommandHandler : IRequestHandler<SavePurchaseOrderCredentialCommand, PurchaseOrderCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SavePurchaseOrderCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<PurchaseOrderCredentialDto> Handle(SavePurchaseOrderCredentialCommand request, CancellationToken ct)
    {
        var e = await request.UpsertAsync(_db.PurchaseOrderCredentials, ct);
        await _db.SaveChangesAsync(ct);
        return PurchaseOrderCredentialDto.From(e);
    }
}

// ============================ Affirm =======================================

public class AffirmCredentialDto : PaymentMethodCredentialDto
{
    public string? PublicKey { get; set; }
    public string? PrivateKeyMasked { get; set; }
    public string? BaseUrl { get; set; }
    public string? JsUrl { get; set; }
    public string? ConfirmationUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? MerchantName { get; set; }

    public static AffirmCredentialDto From(AffirmCredential e)
    {
        var dto = new AffirmCredentialDto
        {
            PublicKey = e.PublicKey, PrivateKeyMasked = AuthorizeNetCredentialDto.Mask(e.PrivateKey), BaseUrl = e.BaseUrl,
            JsUrl = e.JsUrl, ConfirmationUrl = e.ConfirmationUrl, CancelUrl = e.CancelUrl, MerchantName = e.MerchantName,
        };
        dto.Fill(e);
        return dto;
    }
}

public record SaveAffirmCredentialCommand : PaymentMethodCredentialFields, IRequest<AffirmCredentialDto>
{
    public string? PublicKey { get; init; }
    public string? PrivateKey { get; init; }
    public string? BaseUrl { get; init; }
    public string? JsUrl { get; init; }
    public string? ConfirmationUrl { get; init; }
    public string? CancelUrl { get; init; }
    public string? MerchantName { get; init; }
}

public class SaveAffirmCredentialCommandValidator : PaymentMethodFieldsValidator<SaveAffirmCredentialCommand>
{
    public SaveAffirmCredentialCommandValidator()
    {
        RuleFor(x => x.PublicKey).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PrivateKey).NotEmpty().When(x => x.Id is null);
        RuleFor(x => x.BaseUrl).MaximumLength(500).Must(HttpsOrEmpty)
            .WithMessage("API Base URL must be an https URL, e.g. https://sandbox.affirm.com");
        RuleFor(x => x.JsUrl).MaximumLength(500).Must(HttpsOrEmpty)
            .WithMessage("JS URL must be an https URL, e.g. https://cdn1-sandbox.affirm.com/js/v2/affirm.js");
        RuleFor(x => x.ConfirmationUrl).MaximumLength(500).Must(IntegrationCredentialSupport.BeAnAbsoluteHttpUrl)
            .WithMessage("Confirmation URL must be an absolute URL.");
        RuleFor(x => x.CancelUrl).MaximumLength(500).Must(IntegrationCredentialSupport.BeAnAbsoluteHttpUrl)
            .WithMessage("Cancel URL must be an absolute URL.");
        RuleFor(x => x.MerchantName).MaximumLength(100);
    }
}

public class SaveAffirmCredentialCommandHandler : IRequestHandler<SaveAffirmCredentialCommand, AffirmCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveAffirmCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<AffirmCredentialDto> Handle(SaveAffirmCredentialCommand request, CancellationToken ct)
    {
        var e = await request.UpsertAsync(_db.AffirmCredentials, ct);
        e.PublicKey = IntegrationCredentialSupport.Norm(request.PublicKey);
        e.PrivateKey = PaymentMethodCredentials.KeepSecret(request.PrivateKey, e.PrivateKey, nameof(request.PrivateKey), "Private API Key");
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl)?.TrimEnd('/');
        e.JsUrl = IntegrationCredentialSupport.Norm(request.JsUrl);
        e.ConfirmationUrl = IntegrationCredentialSupport.Norm(request.ConfirmationUrl);
        e.CancelUrl = IntegrationCredentialSupport.Norm(request.CancelUrl);
        e.MerchantName = IntegrationCredentialSupport.Norm(request.MerchantName);
        await _db.SaveChangesAsync(ct);
        return AffirmCredentialDto.From(e);
    }
}

// ============================ Hosted PCI ===================================

public class HostedPciCredentialDto : PaymentMethodCredentialDto
{
    public string? ApiUser { get; set; }
    public string? ApiPasswordMasked { get; set; }
    public string? BaseUrl { get; set; }
    public string? SiteId { get; set; }
    public string? Location { get; set; }
    public string? PaymentProfile { get; set; }
    public List<string> AcceptedCardTypes { get; set; } = new();

    public static HostedPciCredentialDto From(HostedPciCredential e)
    {
        var dto = new HostedPciCredentialDto
        {
            ApiUser = e.ApiUser, ApiPasswordMasked = AuthorizeNetCredentialDto.Mask(e.ApiPassword), BaseUrl = e.BaseUrl,
            SiteId = e.SiteId, Location = e.Location, PaymentProfile = e.PaymentProfile,
            AcceptedCardTypes = StripeCardTypes.Split(e.AcceptedCardTypes),
        };
        dto.Fill(e);
        return dto;
    }
}

public record SaveHostedPciCredentialCommand : PaymentMethodCredentialFields, IRequest<HostedPciCredentialDto>
{
    public string? ApiUser { get; init; }
    public string? ApiPassword { get; init; }
    public string? BaseUrl { get; init; }
    public string? SiteId { get; init; }
    public string? Location { get; init; }
    public string? PaymentProfile { get; init; }
    public List<string>? AcceptedCardTypes { get; init; }
}

public class SaveHostedPciCredentialCommandValidator : PaymentMethodFieldsValidator<SaveHostedPciCredentialCommand>
{
    /// <summary>The card types the checkout offers, as Hosted PCI names them once lower-cased.</summary>
    public static readonly string[] CardTypes = { "Visa", "MasterCard", "Amex", "Discover" };

    public SaveHostedPciCredentialCommandValidator()
    {
        RuleFor(x => x.ApiUser).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ApiPassword).NotEmpty().When(x => x.Id is null);
        RuleFor(x => x.BaseUrl).NotEmpty().MaximumLength(500).Must(HttpsOrEmpty)
            .WithMessage("API URL must be an https URL, e.g. https://api.hostedpci.com/");
        RuleFor(x => x.SiteId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PaymentProfile).NotEmpty().MaximumLength(100);
        RuleForEach(x => x.AcceptedCardTypes).Must(c => CardTypes.Contains(c)).WithMessage("Unknown card type.");
    }
}

public class SaveHostedPciCredentialCommandHandler : IRequestHandler<SaveHostedPciCredentialCommand, HostedPciCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveHostedPciCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<HostedPciCredentialDto> Handle(SaveHostedPciCredentialCommand request, CancellationToken ct)
    {
        var e = await request.UpsertAsync(_db.HostedPciCredentials, ct);
        e.ApiUser = IntegrationCredentialSupport.Norm(request.ApiUser);
        e.ApiPassword = PaymentMethodCredentials.KeepSecret(request.ApiPassword, e.ApiPassword, nameof(request.ApiPassword), "Password");
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl);
        e.SiteId = IntegrationCredentialSupport.Norm(request.SiteId);
        e.Location = IntegrationCredentialSupport.Norm(request.Location);
        e.PaymentProfile = IntegrationCredentialSupport.Norm(request.PaymentProfile);
        e.AcceptedCardTypes = StripeCardTypes.Join(request.AcceptedCardTypes);
        await _db.SaveChangesAsync(ct);
        return HostedPciCredentialDto.From(e);
    }
}

// ============================ FortisPay ====================================

public class FortisPayCredentialDto : PaymentMethodCredentialDto
{
    public string? LocationId { get; set; }
    public string? DeveloperId { get; set; }
    public string? UserId { get; set; }
    public string? ApiKeyMasked { get; set; }
    public string? HashKeyMasked { get; set; }
    public string? BaseUrl { get; set; }
    public string? StylesheetUrl { get; set; }

    public static FortisPayCredentialDto From(FortisPayCredential e)
    {
        var dto = new FortisPayCredentialDto
        {
            LocationId = e.LocationId, DeveloperId = e.DeveloperId, UserId = e.UserId,
            ApiKeyMasked = AuthorizeNetCredentialDto.Mask(e.ApiKey), HashKeyMasked = AuthorizeNetCredentialDto.Mask(e.HashKey),
            BaseUrl = e.BaseUrl, StylesheetUrl = e.StylesheetUrl,
        };
        dto.Fill(e);
        return dto;
    }
}

public record SaveFortisPayCredentialCommand : PaymentMethodCredentialFields, IRequest<FortisPayCredentialDto>
{
    public string? LocationId { get; init; }
    public string? DeveloperId { get; init; }
    public string? UserId { get; init; }
    public string? ApiKey { get; init; }
    public string? HashKey { get; init; }
    public string? BaseUrl { get; init; }
    public string? StylesheetUrl { get; init; }
}

public class SaveFortisPayCredentialCommandValidator : PaymentMethodFieldsValidator<SaveFortisPayCredentialCommand>
{
    public SaveFortisPayCredentialCommandValidator()
    {
        RuleFor(x => x.LocationId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeveloperId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ApiKey).NotEmpty().When(x => x.Id is null);
        RuleFor(x => x.HashKey).NotEmpty().When(x => x.Id is null);
        RuleFor(x => x.BaseUrl).NotEmpty().MaximumLength(500).Must(HttpsOrEmpty)
            .WithMessage("API URL must be an https URL, e.g. https://api.zeamster.com");
        RuleFor(x => x.StylesheetUrl).MaximumLength(500).Must(HttpsOrEmpty)
            .WithMessage("Stylesheet URL must be a full https URL.");
    }
}

public class SaveFortisPayCredentialCommandHandler : IRequestHandler<SaveFortisPayCredentialCommand, FortisPayCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveFortisPayCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<FortisPayCredentialDto> Handle(SaveFortisPayCredentialCommand request, CancellationToken ct)
    {
        var e = await request.UpsertAsync(_db.FortisPayCredentials, ct);
        e.LocationId = IntegrationCredentialSupport.Norm(request.LocationId);
        e.DeveloperId = IntegrationCredentialSupport.Norm(request.DeveloperId);
        e.UserId = IntegrationCredentialSupport.Norm(request.UserId);
        e.ApiKey = PaymentMethodCredentials.KeepSecret(request.ApiKey, e.ApiKey, nameof(request.ApiKey), "API Key");
        e.HashKey = PaymentMethodCredentials.KeepSecret(request.HashKey, e.HashKey, nameof(request.HashKey), "Hash Key");
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl)?.TrimEnd('/');
        e.StylesheetUrl = IntegrationCredentialSupport.Norm(request.StylesheetUrl);
        await _db.SaveChangesAsync(ct);
        return FortisPayCredentialDto.From(e);
    }
}

// ============================ CardPointe ===================================

public class CardPointeCredentialDto : PaymentMethodCredentialDto
{
    public string? ApiUsername { get; set; }
    public string? ApiPasswordMasked { get; set; }
    public string? MerchantId { get; set; }
    public string? Site { get; set; }
    public string? CustomCss { get; set; }
    public bool LoggingEnabled { get; set; }

    public static CardPointeCredentialDto From(CardPointeCredential e)
    {
        var dto = new CardPointeCredentialDto
        {
            ApiUsername = e.ApiUsername, ApiPasswordMasked = AuthorizeNetCredentialDto.Mask(e.ApiPassword),
            MerchantId = e.MerchantId, Site = e.Site, CustomCss = e.CustomCss, LoggingEnabled = e.LoggingEnabled,
        };
        dto.Fill(e);
        return dto;
    }
}

public record SaveCardPointeCredentialCommand : PaymentMethodCredentialFields, IRequest<CardPointeCredentialDto>
{
    public string? ApiUsername { get; init; }
    public string? ApiPassword { get; init; }
    public string? MerchantId { get; init; }
    public string? Site { get; init; }
    public string? CustomCss { get; init; }
    public bool LoggingEnabled { get; init; }
}

public class SaveCardPointeCredentialCommandValidator : PaymentMethodFieldsValidator<SaveCardPointeCredentialCommand>
{
    public SaveCardPointeCredentialCommandValidator()
    {
        RuleFor(x => x.ApiUsername).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ApiPassword).NotEmpty().When(x => x.Id is null);
        RuleFor(x => x.MerchantId).NotEmpty().MaximumLength(50);
        // Part of the host name the API password is sent to, so only a plain host label is accepted.
        RuleFor(x => x.Site).NotEmpty().MaximumLength(60)
            .Must(s => string.IsNullOrWhiteSpace(s) || Regex.IsMatch(s.Trim(), "^[A-Za-z0-9][A-Za-z0-9-]*$"))
            .WithMessage("Site is the first part of the CardPointe host only, e.g. fts for https://fts.cardconnect.com");
        RuleFor(x => x.CustomCss).MaximumLength(4000);
    }
}

public class SaveCardPointeCredentialCommandHandler : IRequestHandler<SaveCardPointeCredentialCommand, CardPointeCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveCardPointeCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CardPointeCredentialDto> Handle(SaveCardPointeCredentialCommand request, CancellationToken ct)
    {
        var e = await request.UpsertAsync(_db.CardPointeCredentials, ct);
        e.ApiUsername = IntegrationCredentialSupport.Norm(request.ApiUsername);
        e.ApiPassword = PaymentMethodCredentials.KeepSecret(request.ApiPassword, e.ApiPassword, nameof(request.ApiPassword), "API Password");
        e.MerchantId = IntegrationCredentialSupport.Norm(request.MerchantId);
        e.Site = IntegrationCredentialSupport.Norm(request.Site);
        e.CustomCss = IntegrationCredentialSupport.Norm(request.CustomCss);
        e.LoggingEnabled = request.LoggingEnabled;
        await _db.SaveChangesAsync(ct);
        return CardPointeCredentialDto.From(e);
    }
}

/// <summary>PHP "Test Credentials": inquireMerchant with one saved row.</summary>
public record TestCardPointeCredentialCommand(Guid Id) : IRequest<GatewayTestResult>;

public class TestCardPointeCredentialCommandHandler : IRequestHandler<TestCardPointeCredentialCommand, GatewayTestResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICardPointeClient _client;

    public TestCardPointeCredentialCommandHandler(IApplicationDbContext db, ICardPointeClient client)
    {
        _db = db;
        _client = client;
    }

    public async Task<GatewayTestResult> Handle(TestCardPointeCredentialCommand request, CancellationToken ct)
        => await _client.TestCredentialAsync(await IntegrationCredentialSupport.GetAsync(_db.CardPointeCredentials, request.Id, ct), ct);
}

// ============================ List / get / delete ==========================
// One command each, keyed by provider: the five tables behave identically here.

public record ListPaymentMethodCredentialsQuery(PaymentMethodType Method) : IRequest<IReadOnlyList<IntegrationCredentialListItemDto>>;

public class ListPaymentMethodCredentialsQueryHandler
    : IRequestHandler<ListPaymentMethodCredentialsQuery, IReadOnlyList<IntegrationCredentialListItemDto>>
{
    private readonly IApplicationDbContext _db;
    public ListPaymentMethodCredentialsQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<IReadOnlyList<IntegrationCredentialListItemDto>> Handle(ListPaymentMethodCredentialsQuery request, CancellationToken ct)
        => request.Method switch
        {
            PaymentMethodType.PurchaseOrder => IntegrationCredentialSupport.ListAsync(_db.PurchaseOrderCredentials, ct),
            PaymentMethodType.Affirm => IntegrationCredentialSupport.ListAsync(_db.AffirmCredentials, ct, c => c.BaseUrl),
            PaymentMethodType.HostedPci => IntegrationCredentialSupport.ListAsync(_db.HostedPciCredentials, ct, c => c.BaseUrl),
            PaymentMethodType.FortisPay => IntegrationCredentialSupport.ListAsync(_db.FortisPayCredentials, ct, c => c.BaseUrl),
            PaymentMethodType.CardPointe => IntegrationCredentialSupport.ListAsync(_db.CardPointeCredentials, ct, c => c.Host),
            _ => throw new NotFoundException("Payment method", request.Method),
        };
}

public record GetPaymentMethodCredentialQuery(PaymentMethodType Method, Guid Id) : IRequest<PaymentMethodCredentialDto>;

public class GetPaymentMethodCredentialQueryHandler : IRequestHandler<GetPaymentMethodCredentialQuery, PaymentMethodCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public GetPaymentMethodCredentialQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaymentMethodCredentialDto> Handle(GetPaymentMethodCredentialQuery request, CancellationToken ct)
        => request.Method switch
        {
            PaymentMethodType.PurchaseOrder => PurchaseOrderCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.PurchaseOrderCredentials, request.Id, ct)),
            PaymentMethodType.Affirm => AffirmCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.AffirmCredentials, request.Id, ct)),
            PaymentMethodType.HostedPci => HostedPciCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.HostedPciCredentials, request.Id, ct)),
            PaymentMethodType.FortisPay => FortisPayCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.FortisPayCredentials, request.Id, ct)),
            PaymentMethodType.CardPointe => CardPointeCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.CardPointeCredentials, request.Id, ct)),
            _ => throw new NotFoundException("Payment method", request.Method),
        };
}

public record DeletePaymentMethodCredentialCommand(PaymentMethodType Method, Guid Id) : IRequest;

public class DeletePaymentMethodCredentialCommandHandler : IRequestHandler<DeletePaymentMethodCredentialCommand>
{
    private readonly IApplicationDbContext _db;
    public DeletePaymentMethodCredentialCommandHandler(IApplicationDbContext db) => _db = db;

    public Task Handle(DeletePaymentMethodCredentialCommand request, CancellationToken ct)
        => request.Method switch
        {
            PaymentMethodType.PurchaseOrder => IntegrationCredentialSupport.DeleteAsync(_db.PurchaseOrderCredentials, _db, request.Id, ct),
            PaymentMethodType.Affirm => IntegrationCredentialSupport.DeleteAsync(_db.AffirmCredentials, _db, request.Id, ct),
            PaymentMethodType.HostedPci => IntegrationCredentialSupport.DeleteAsync(_db.HostedPciCredentials, _db, request.Id, ct),
            PaymentMethodType.FortisPay => IntegrationCredentialSupport.DeleteAsync(_db.FortisPayCredentials, _db, request.Id, ct),
            PaymentMethodType.CardPointe => IntegrationCredentialSupport.DeleteAsync(_db.CardPointeCredentials, _db, request.Id, ct),
            _ => throw new NotFoundException("Payment method", request.Method),
        };
}

// ============================ Public checkout config =======================

/// <summary>What the checkout page needs to draw the hosted card fields. No secrets.</summary>
public class PublicHostedCardConfigDto
{
    public bool Configured { get; set; }
    /// <summary>CardPointe: the hosted tokenizer page.</summary>
    public string? TokenizerUrl { get; set; }
    public string? SiteId { get; set; }
    public string? Location { get; set; }
    public List<string> AcceptedCardTypes { get; set; } = new();
}

public record GetPublicHostedCardConfigQuery(PaymentMethodType Method) : IRequest<PublicHostedCardConfigDto>;

public class GetPublicHostedCardConfigQueryHandler : IRequestHandler<GetPublicHostedCardConfigQuery, PublicHostedCardConfigDto>
{
    private readonly IApplicationDbContext _db;
    public GetPublicHostedCardConfigQueryHandler(IApplicationDbContext db) => _db = db;

    // CardPointe tokenizer labels and placeholders (its own defaults are "Card Number", "Expiration Date", "CVV").
    private const string CardPointeLabels =
        "&cardlabel=Card%20number&expirylabel=Expiry%20date&cvvlabel=CVV" +
        "&placeholder=1234%205678%209012%203456&placeholdermonth=Month&placeholderyear=Year&placeholdercvv=123";

    // Vertical layout: card number full width, month and year side by side, CVV half width. Matches the checkout's
    // Quasar outlined dense inputs (40px, 4px radius, grey border, primary focus ring). Unquoted font names only:
    // the tokenizer passes the css parameter straight into its page.
    public const string CardPointeCss =
        "body{margin:0;padding:1px;font-family:-apple-system,BlinkMacSystemFont,Segoe UI,Roboto,Arial,sans-serif;font-size:14px;color:#1d1d1d}" +
        "br{display:none}" +
        "label{display:block;margin:0 0 4px;font-size:12px;font-weight:500;color:#616161}" +
        "input,select{box-sizing:border-box;height:40px;margin:0 0 12px;padding:0 12px;border:1px solid #c2c2c2;border-radius:4px;" +
        "background:#fff;font-family:inherit;font-size:14px;color:#1d1d1d;outline:none}" +
        "input:hover,select:hover{border-color:#1d1d1d}" +
        "input:focus,select:focus{border-color:#1565c0;box-shadow:0 0 0 1px #1565c0}" +
        "input{width:100%}" +
        "select{width:calc(50% - 4px)}" +
        "select:first-of-type{margin-right:8px}" +
        "#cccvvfield{width:calc(50% - 4px)}" +
        ".error{border-color:#c62828;color:#c62828}";

    public async Task<PublicHostedCardConfigDto> Handle(GetPublicHostedCardConfigQuery request, CancellationToken ct)
        => await PaymentMethodCredentials.ActiveAsync(_db, request.Method, ct) switch
        {
            CardPointeCredential { IsConfigured: true } c => new PublicHostedCardConfigDto
            {
                Configured = true,
                // PHP cardpointe.blade iframe parameters, drawn like the checkout's own outlined fields. The admin's
                // custom CSS comes after the default, so it overrides it.
                TokenizerUrl = $"{c.Host}/itoke/ajax-tokenizer.html?useexpiry=true&usecvv=true&formatinput=true&invalidcreditcardevent=true" +
                    "&invalidcvvevent=true&invalidexpiryevent=true&orientation=vertical&tokenizewheninactive=true&inactivityto=500" +
                    "&cardnumbernumericonly=true" + CardPointeLabels +
                    "&css=" + Uri.EscapeDataString(CardPointeCss + (c.CustomCss ?? string.Empty)),
            },
            HostedPciCredential { IsConfigured: true } h => new PublicHostedCardConfigDto
            {
                Configured = true, SiteId = h.SiteId, Location = h.Location,
                AcceptedCardTypes = StripeCardTypes.Split(h.AcceptedCardTypes) is { Count: > 0 } accepted
                    ? accepted : SaveHostedPciCredentialCommandValidator.CardTypes.ToList(),
            },
            _ => new PublicHostedCardConfigDto(),
        };
}
