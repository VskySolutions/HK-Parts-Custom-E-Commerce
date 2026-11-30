using System.Text.Json;
using FluentValidation;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// Country Settings (PHP parity: Settings → Country, the <c>allow_billing</c> / <c>allow_shipping</c> flags on
/// <c>countries</c>). Only the countries switched OFF are stored, as ISO 3166-1 alpha-2 codes in two
/// <c>Countries.*</c> platform settings, so a country nobody has touched is allowed — the app's behaviour before
/// this setting existed. The storefront hides the switched-off countries and placement refuses them.
/// </summary>
public class CountrySettingsDto
{
    /// <summary>Countries a buyer may NOT use as the billing address.</summary>
    public List<string> BillingDisallowed { get; set; } = new();

    /// <summary>Countries a buyer may NOT ship to (also limits the customer address book, like PHP).</summary>
    public List<string> ShippingDisallowed { get; set; } = new();
}

public static class CountrySettingsStore
{
    public const string BillingDisallowedKey = "Countries.BillingDisallowed";
    public const string ShippingDisallowedKey = "Countries.ShippingDisallowed";

    public static async Task<CountrySettingsDto> LoadAsync(ISettingsService? settings, CancellationToken ct)
    {
        var dto = new CountrySettingsDto();
        if (settings is null)
            return dto;
        dto.BillingDisallowed = Parse(await settings.GetValueAsync(BillingDisallowedKey, ct));
        dto.ShippingDisallowed = Parse(await settings.GetValueAsync(ShippingDisallowedKey, ct));
        return dto;
    }

    public static async Task SaveAsync(ISettingsService settings, CountrySettingsDto s, CancellationToken ct)
    {
        await settings.SetAsync(BillingDisallowedKey, JsonSerializer.Serialize(Normalize(s.BillingDisallowed)), ct);
        await settings.SetAsync(ShippingDisallowedKey, JsonSerializer.Serialize(Normalize(s.ShippingDisallowed)), ct);
    }

    public static bool BillingAllowed(CountrySettingsDto s, string? countryCode) => Allowed(s.BillingDisallowed, countryCode);
    public static bool ShippingAllowed(CountrySettingsDto s, string? countryCode) => Allowed(s.ShippingDisallowed, countryCode);

    /// <summary>A blank country is not judged here (the address checks report it as missing).</summary>
    private static bool Allowed(List<string> disallowed, string? countryCode) =>
        string.IsNullOrWhiteSpace(countryCode)
        || !disallowed.Contains(countryCode.Trim().ToUpperInvariant(), StringComparer.Ordinal);

    internal static List<string> Normalize(IEnumerable<string>? codes) =>
        (codes ?? Enumerable.Empty<string>())
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToList();

    private static List<string> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return new();
        try { return Normalize(JsonSerializer.Deserialize<List<string>>(raw)); }
        catch (JsonException) { return new(); }
    }
}

/// <summary>Admin and storefront read of the country settings (no secrets, so one query serves both).</summary>
public record GetCountrySettingsQuery : IRequest<CountrySettingsDto>;

public class GetCountrySettingsQueryHandler : IRequestHandler<GetCountrySettingsQuery, CountrySettingsDto>
{
    private readonly ISettingsService _settings;

    public GetCountrySettingsQueryHandler(ISettingsService settings) => _settings = settings;

    public Task<CountrySettingsDto> Handle(GetCountrySettingsQuery request, CancellationToken ct) =>
        CountrySettingsStore.LoadAsync(_settings, ct);
}

public record UpdateCountrySettingsCommand(List<string>? BillingDisallowed, List<string>? ShippingDisallowed)
    : IRequest<CountrySettingsDto>;

public class UpdateCountrySettingsCommandValidator : AbstractValidator<UpdateCountrySettingsCommand>
{
    public UpdateCountrySettingsCommandValidator()
    {
        RuleForEach(x => x.BillingDisallowed).Matches("^[A-Za-z]{2}$").WithMessage("Use two-letter country codes.");
        RuleForEach(x => x.ShippingDisallowed).Matches("^[A-Za-z]{2}$").WithMessage("Use two-letter country codes.");
        RuleFor(x => x.BillingDisallowed).Must(l => l == null || l.Count <= 300);
        RuleFor(x => x.ShippingDisallowed).Must(l => l == null || l.Count <= 300);
    }
}

public class UpdateCountrySettingsCommandHandler : IRequestHandler<UpdateCountrySettingsCommand, CountrySettingsDto>
{
    private readonly ISettingsService _settings;

    public UpdateCountrySettingsCommandHandler(ISettingsService settings) => _settings = settings;

    public async Task<CountrySettingsDto> Handle(UpdateCountrySettingsCommand r, CancellationToken ct)
    {
        await CountrySettingsStore.SaveAsync(_settings, new CountrySettingsDto
        {
            BillingDisallowed = CountrySettingsStore.Normalize(r.BillingDisallowed),
            ShippingDisallowed = CountrySettingsStore.Normalize(r.ShippingDisallowed),
        }, ct);
        return await CountrySettingsStore.LoadAsync(_settings, ct);
    }
}
