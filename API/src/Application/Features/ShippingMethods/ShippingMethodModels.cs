using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.ShippingMethods;

/// <summary>A per-zone rate override for a shipping method (AC-SHP-003.5).</summary>
public class ShippingMethodZoneRateDto
{
    public Guid Id { get; set; }
    public Guid ShippingZoneId { get; set; }
    public string? ShippingZoneName { get; set; }
    public decimal Rate { get; set; }

    public static ShippingMethodZoneRateDto From(ShippingMethodZoneRate r) => new()
    {
        Id = r.Id,
        ShippingZoneId = r.ShippingZoneId,
        ShippingZoneName = r.ShippingZone?.Name,
        Rate = r.Rate,
    };
}

/// <summary>A single per-zone rate override supplied when creating/updating a shipping method.</summary>
public record ShippingMethodZoneRateInput(Guid ShippingZoneId, decimal Rate);

/// <summary>
/// A built-in (non-carrier) shipping method: flat-rate, weight-based, price-based, or free-shipping
/// threshold, with optional per-zone rate overrides (REQ-SHP-003).
/// </summary>
public class ShippingMethodDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ShippingMethodType MethodType { get; set; }
    public decimal? FlatRate { get; set; }
    public decimal? FreeShippingThreshold { get; set; }
    public string? TiersJson { get; set; }
    public bool FlatRatePerItem { get; set; }
    public string? TableRateBy { get; set; }
    public decimal? FflFlatRate { get; set; }
    public bool InternationalViaUsps { get; set; }
    public decimal? InternationalFallbackRate { get; set; }
    public int? TransitDays { get; set; }
    public decimal? HandlingFee { get; set; }
    public decimal? MinimumOrderAmount { get; set; }
    public List<string> ShipToCountries { get; set; } = new();
    public bool IsEnabled { get; set; }
    public int DisplayOrder { get; set; }
    public IReadOnlyList<ShippingMethodZoneRateDto> ZoneRates { get; set; } = new List<ShippingMethodZoneRateDto>();

    public static ShippingMethodDto From(ShippingMethod m) => new()
    {
        Id = m.Id,
        Name = m.Name,
        MethodType = m.MethodType,
        FlatRate = m.FlatRate,
        FreeShippingThreshold = m.FreeShippingThreshold,
        TiersJson = m.TiersJson,
        FlatRatePerItem = m.FlatRatePerItem,
        TableRateBy = m.TableRateBy,
        FflFlatRate = m.FflFlatRate,
        InternationalViaUsps = m.InternationalViaUsps,
        InternationalFallbackRate = m.InternationalFallbackRate,
        TransitDays = m.TransitDays,
        HandlingFee = m.HandlingFee,
        MinimumOrderAmount = m.MinimumOrderAmount,
        ShipToCountries = ShippingMethodRules.SplitCountries(m.ShipToCountries),
        IsEnabled = m.IsEnabled,
        DisplayOrder = m.DisplayOrder,
        ZoneRates = m.ZoneRates
            .OrderBy(r => r.ShippingZone != null ? r.ShippingZone.Name : string.Empty)
            .Select(ShippingMethodZoneRateDto.From)
            .ToList(),
    };
}

/// <summary>Validation helpers shared by the create/update shipping-method validators.</summary>
public static class ShippingMethodRules
{
    public const string ByWeight = "Weight";
    public const string ByPrice = "Price";

    private sealed record TableRow(decimal? Min, decimal? Max, decimal? Rate);

    /// <summary>What is wrong with a table-rate list ([{"min","max","rate"}]), or null. PHP rules: numbers, max at least .01.</summary>
    public static string? TableRateError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        List<TableRow>? rows;
        try
        {
            rows = System.Text.Json.JsonSerializer.Deserialize<List<TableRow>>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (System.Text.Json.JsonException)
        {
            return "The table rates are not valid.";
        }
        if (rows is null || rows.Any(r => r?.Min is null || r.Max is null || r.Rate is null))
            return "Every table rate needs a minimum, a maximum and a rate.";
        if (rows.Any(r => r.Min < 0 || r.Max < 0.01m || r.Max < r.Min || r.Rate < 0))
            return "Each table rate needs a minimum of 0 or more, a maximum at least the minimum, and a rate of 0 or more.";
        var sorted = rows.OrderBy(r => r.Min).ToList();
        for (var i = 1; i < sorted.Count; i++)
            if (sorted[i].Min < sorted[i - 1].Max)
                return $"The ranges {sorted[i - 1].Min:0.##}-{sorted[i - 1].Max:0.##} and {sorted[i].Min:0.##}-{sorted[i].Max:0.##} overlap.";
        return null;
    }

    /// <summary>Upper-cased, de-duplicated "US,CA"; null when no country is listed (= all countries).</summary>
    public static string? JoinCountries(IEnumerable<string>? codes)
    {
        var list = (codes ?? Enumerable.Empty<string>())
            .Select(c => c.Trim().ToUpperInvariant())
            .Where(c => c.Length > 0)
            .Distinct()
            .ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    public static List<string> SplitCountries(string? csv) =>
        (csv ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToList();

    /// <summary>Null/blank, or a JSON array — the rate engine ignores a tier list it cannot parse.</summary>
    public static bool BeValidTierJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return true;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array;
        }
        catch (System.Text.Json.JsonException)
        {
            return false;
        }
    }
}
