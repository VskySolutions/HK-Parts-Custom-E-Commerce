namespace HKPartsEcommerce.Application.Common.Models;

/// <summary>
/// USPS REST mail classes the store can offer (docs/usps-shipping-requirements.md US-16, US-24). Web Tools
/// First-Class Package, Parcel Select Ground and Standard Post are all folded into USPS Ground Advantage.
/// </summary>
public static class UspsMailClasses
{
    /// <summary>One entry of the allowed-domestic-services list.</summary>
    /// <param name="Code">Stored value. "MAILCLASS[:RATEINDICATOR[:VARIANT]]"; the variant only names the option.</param>
    /// <param name="Name">Shown at checkout after the display name.</param>
    /// <param name="MailClass">USPS REST mail class that is priced.</param>
    /// <param name="RateIndicator">USPS REST rate indicator that is priced.</param>
    /// <param name="Unavailable">Why USPS cannot price it today; such entries are listed but cannot be chosen.</param>
    public sealed record DomesticService(string Code, string Name, string MailClass, string RateIndicator, string? Unavailable = null);

    private const string Discontinued = "USPS no longer sells this packaging, so the REST API has no rate for it.";
    private const string SundayHoliday = "Sunday/Holiday delivery is a USPS extra service that is not priced yet.";

    /// <summary>
    /// Every domestic service: the legacy site's 48 Web Tools CLASSIDs (USPS::getClassCodes, PHP id in the comment)
    /// mapped to the REST mail class and rate indicator, plus the REST-only classes. First-Class Mail, First-Class
    /// Package Service and Standard Post are now USPS Ground Advantage. Hold For Pickup is free, so it is priced like
    /// the same service delivered; the Gift Card, Window and Small Flat Rate Envelopes cost the same as the Flat Rate
    /// Envelope.
    /// </summary>
    public static readonly IReadOnlyList<DomesticService> DomesticServices = new DomesticService[]
    {
        new("USPS_GROUND_ADVANTAGE", "Ground Advantage", "USPS_GROUND_ADVANTAGE", "SP"),
        new("FIRST-CLASS_MAIL", "Ground Advantage", "USPS_GROUND_ADVANTAGE", "SP"),                                   // 0
        new("FIRST-CLASS_PACKAGE_SERVICE", "Ground Advantage", "USPS_GROUND_ADVANTAGE", "SP"),                        // 61
        new("FIRST-CLASS_PACKAGE_SERVICE:SP:HFP", "Ground Advantage Hold For Pickup", "USPS_GROUND_ADVANTAGE", "SP"), // 53
        new("STANDARD_POST", "Ground Advantage", "USPS_GROUND_ADVANTAGE", "SP"),                                      // 4
        new("FIRST-CLASS_MAIL:POSTCARD", "First-Class Mail Large Postcards", "FIRST-CLASS_MAIL", "SP",
            "Postcards are letter mail; USPS does not price a parcel as a postcard."),                                // 15

        new("PRIORITY_MAIL", "Priority Mail", "PRIORITY_MAIL", "SP"),                                                 // 1
        new("PRIORITY_MAIL:SP:HFP", "Priority Mail Hold For Pickup", "PRIORITY_MAIL", "SP"),                          // 33
        new("PRIORITY_MAIL:FE", "Priority Mail Flat Rate Envelope", "PRIORITY_MAIL", "FE"),                           // 16
        new("PRIORITY_MAIL:FE:HFP", "Priority Mail Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FE"),       // 37
        new("PRIORITY_MAIL:FE:GIFTCARD", "Priority Mail Gift Card Flat Rate Envelope", "PRIORITY_MAIL", "FE"),        // 38
        new("PRIORITY_MAIL:FE:GIFTCARD_HFP", "Priority Mail Gift Card Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FE"), // 39
        new("PRIORITY_MAIL:FE:WINDOW", "Priority Mail Window Flat Rate Envelope", "PRIORITY_MAIL", "FE"),             // 40
        new("PRIORITY_MAIL:FE:WINDOW_HFP", "Priority Mail Window Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FE"), // 41
        new("PRIORITY_MAIL:FE:SMALL", "Priority Mail Small Flat Rate Envelope", "PRIORITY_MAIL", "FE"),               // 42
        new("PRIORITY_MAIL:FE:SMALL_HFP", "Priority Mail Small Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FE"), // 43
        new("PRIORITY_MAIL:FP", "Priority Mail Padded Flat Rate Envelope", "PRIORITY_MAIL", "FP"),                    // 29
        new("PRIORITY_MAIL:FP:HFP", "Priority Mail Padded Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FP"), // 46
        new("PRIORITY_MAIL:FA", "Priority Mail Legal Flat Rate Envelope", "PRIORITY_MAIL", "FA"),                     // 44
        new("PRIORITY_MAIL:FA:HFP", "Priority Mail Legal Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL", "FA"), // 45
        new("PRIORITY_MAIL:FS", "Priority Mail Small Flat Rate Box", "PRIORITY_MAIL", "FS"),                          // 28
        new("PRIORITY_MAIL:FS:HFP", "Priority Mail Small Flat Rate Box Hold For Pickup", "PRIORITY_MAIL", "FS"),      // 36
        new("PRIORITY_MAIL:FB", "Priority Mail Medium Flat Rate Box", "PRIORITY_MAIL", "FB"),                         // 17
        new("PRIORITY_MAIL:FB:HFP", "Priority Mail Medium Flat Rate Box Hold For Pickup", "PRIORITY_MAIL", "FB"),     // 35
        new("PRIORITY_MAIL:PL", "Priority Mail Large Flat Rate Box", "PRIORITY_MAIL", "PL"),                          // 22
        new("PRIORITY_MAIL:PL:HFP", "Priority Mail Large Flat Rate Box Hold For Pickup", "PRIORITY_MAIL", "PL"),      // 34
        new("PRIORITY_MAIL:REGIONAL_A", "Priority Mail Regional Rate Box A", "PRIORITY_MAIL", "SP", Discontinued),    // 47
        new("PRIORITY_MAIL:REGIONAL_A:HFP", "Priority Mail Regional Rate Box A Hold For Pickup", "PRIORITY_MAIL", "SP", Discontinued), // 48
        new("PRIORITY_MAIL:REGIONAL_B", "Priority Mail Regional Rate Box B", "PRIORITY_MAIL", "SP", Discontinued),    // 49
        new("PRIORITY_MAIL:REGIONAL_B:HFP", "Priority Mail Regional Rate Box B Hold For Pickup", "PRIORITY_MAIL", "SP", Discontinued), // 50
        new("PRIORITY_MAIL:REGIONAL_C", "Priority Mail Regional Rate Box C", "PRIORITY_MAIL", "SP", Discontinued),    // 58
        new("PRIORITY_MAIL:REGIONAL_C:HFP", "Priority Mail Regional Rate Box C Hold For Pickup", "PRIORITY_MAIL", "SP", Discontinued), // 59

        new("PRIORITY_MAIL_EXPRESS", "Priority Mail Express", "PRIORITY_MAIL_EXPRESS", "PA"),                         // 3
        new("PRIORITY_MAIL_EXPRESS:PA:HFP", "Priority Mail Express Hold For Pickup", "PRIORITY_MAIL_EXPRESS", "PA"),  // 2
        new("PRIORITY_MAIL_EXPRESS:E4", "Priority Mail Express Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "E4"),   // 13
        new("PRIORITY_MAIL_EXPRESS:E4:HFP", "Priority Mail Express Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL_EXPRESS", "E4"), // 27
        new("PRIORITY_MAIL_EXPRESS:E6", "Priority Mail Express Legal Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "E6"), // 30
        new("PRIORITY_MAIL_EXPRESS:E6:HFP", "Priority Mail Express Legal Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL_EXPRESS", "E6"), // 31
        new("PRIORITY_MAIL_EXPRESS:FP", "Priority Mail Express Padded Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "FP"), // 62
        new("PRIORITY_MAIL_EXPRESS:FP:HFP", "Priority Mail Express Padded Flat Rate Envelope Hold For Pickup", "PRIORITY_MAIL_EXPRESS", "FP"), // 63
        new("PRIORITY_MAIL_EXPRESS:BOXES", "Priority Mail Express Flat Rate Boxes", "PRIORITY_MAIL_EXPRESS", "PA", Discontinued), // 55
        new("PRIORITY_MAIL_EXPRESS:BOXES:HFP", "Priority Mail Express Flat Rate Boxes Hold For Pickup", "PRIORITY_MAIL_EXPRESS", "PA", Discontinued), // 56
        new("PRIORITY_MAIL_EXPRESS:PA:SUNDAY", "Priority Mail Express Sunday/Holiday Delivery", "PRIORITY_MAIL_EXPRESS", "PA", SundayHoliday), // 23
        new("PRIORITY_MAIL_EXPRESS:E4:SUNDAY", "Priority Mail Express Sunday/Holiday Delivery Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "E4", SundayHoliday), // 25
        new("PRIORITY_MAIL_EXPRESS:E6:SUNDAY", "Priority Mail Express Sunday/Holiday Delivery Legal Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "E6", SundayHoliday), // 32
        new("PRIORITY_MAIL_EXPRESS:BOXES:SUNDAY", "Priority Mail Express Sunday/Holiday Delivery Flat Rate Boxes", "PRIORITY_MAIL_EXPRESS", "PA", SundayHoliday), // 57
        new("PRIORITY_MAIL_EXPRESS:FP:SUNDAY", "Priority Mail Express Sunday/Holiday Delivery Padded Flat Rate Envelope", "PRIORITY_MAIL_EXPRESS", "FP", SundayHoliday), // 64

        new("PARCEL_SELECT", "Parcel Select", "PARCEL_SELECT", "SP"),
        new("MEDIA_MAIL", "Media Mail", "MEDIA_MAIL", "SP"),                                                          // 6
        new("LIBRARY_MAIL", "Library Mail", "LIBRARY_MAIL", "SP"),                                                    // 7
        new("BOUND_PRINTED_MATTER", "Bound Printed Matter", "BOUND_PRINTED_MATTER", "SP"),
    };

    private static readonly IReadOnlyDictionary<string, DomesticService> ServiceByCode =
        DomesticServices.ToDictionary(s => s.Code, StringComparer.OrdinalIgnoreCase);

    /// <summary>The domestic services USPS can price (code to name): what may be saved and quoted.</summary>
    public static readonly IReadOnlyDictionary<string, string> Domestic = DomesticServices
        .Where(s => s.Unavailable is null)
        .ToDictionary(s => s.Code, s => s.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The mail class and rate indicator sent to USPS for a domestic service code. An unlisted code is read as
    /// "MAILCLASS[:XX]"; a plain class uses its single-piece indicator ("PA" for Priority Mail Express, else "SP").
    /// </summary>
    public static (string MailClass, string RateIndicator) Parse(string code)
    {
        if (ServiceByCode.TryGetValue(code.Trim(), out var known))
            return (known.MailClass, known.RateIndicator);
        var parts = code.Split(':', 3, StringSplitOptions.TrimEntries);
        var mailClass = parts[0].ToUpperInvariant();
        if (parts.Length >= 2 && parts[1].Length > 0)
            return (mailClass, parts[1].ToUpperInvariant());
        return (mailClass, mailClass == "PRIORITY_MAIL_EXPRESS" ? "PA" : "SP");
    }

    public static readonly IReadOnlyDictionary<string, string> International = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["PRIORITY_MAIL_INTERNATIONAL"] = "Priority Mail International",
        ["PRIORITY_MAIL_EXPRESS_INTERNATIONAL"] = "Priority Mail Express International",
        ["FIRST-CLASS_PACKAGE_INTERNATIONAL_SERVICE"] = "First-Class Package International",
    };

    /// <summary>US-16 default allowed domestic list.</summary>
    public static readonly IReadOnlyList<string> DefaultDomestic =
        new[] { "USPS_GROUND_ADVANTAGE", "PRIORITY_MAIL", "PRIORITY_MAIL_EXPRESS" };

    /// <summary>US-24 default allowed international list.</summary>
    public static readonly IReadOnlyList<string> DefaultInternational =
        new[] { "PRIORITY_MAIL_INTERNATIONAL", "PRIORITY_MAIL_EXPRESS_INTERNATIONAL", "FIRST-CLASS_PACKAGE_INTERNATIONAL_SERVICE" };

    public static readonly IReadOnlyList<string> PriceTypes = new[] { "RETAIL", "COMMERCIAL" };

    public static string NameOf(string mailClass)
        => Domestic.TryGetValue(mailClass, out var d) ? d
         : International.TryGetValue(mailClass, out var i) ? i
         : mailClass.Replace('_', ' ');

    /// <summary>Splits a stored comma-separated list into trimmed, upper-cased, de-duplicated values.</summary>
    public static List<string> SplitList(string? csv)
        => string.IsNullOrWhiteSpace(csv)
            ? new List<string>()
            : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.ToUpperInvariant())
                .Distinct()
                .ToList();

    public static string? JoinList(IEnumerable<string>? values)
    {
        var list = values?
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();
        return list is { Count: > 0 } ? string.Join(",", list) : null;
    }
}
