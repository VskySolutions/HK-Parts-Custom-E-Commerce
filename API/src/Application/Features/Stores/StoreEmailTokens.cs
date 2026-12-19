using System.Net;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Stores;

/// <summary>
/// Store Information email tokens from the primary store, matching PHP's [store_name], [store_hours],
/// [customer_service_number] and [support_email], plus the footer address. Values are HTML-encoded because
/// templates are HTML. Callers' own variables still win (an order email's {{storeName}} is its assigned store).
/// </summary>
public static class StoreEmailTokens
{
    public const string StoreName = "storeName";
    public const string StoreHours = "storeHours";
    public const string CustomerServiceNumber = "customerServiceNumber";
    public const string SupportEmail = "supportEmail";
    public const string FooterAddress = "footerAddress";
    public const string StoreContactBlock = "storeContactBlock";

    public static async Task<IReadOnlyDictionary<string, string>> BuildAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var store = await StoreScope.PrimaryAsync(db, ct);
        static string H(string? v) => WebUtility.HtmlEncode(v?.Trim() ?? string.Empty);

        var address = store?.Address is { } a
            ? string.Join(", ", new[]
              {
                  a.AddressLine1, a.AddressLine2, a.City,
                  string.Join(" ", new[] { a.StateProvince, a.PostalCode }.Where(x => !string.IsNullOrWhiteSpace(x))),
              }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : null;

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [StoreName] = H(string.IsNullOrWhiteSpace(store?.DisplayName) ? store?.Name : store!.DisplayName),
            [StoreHours] = H(store?.Hours),
            [CustomerServiceNumber] = H(store?.ContactPhone),
            [SupportEmail] = H(store?.ContactEmail),
            [FooterAddress] = H(address),
            [StoreContactBlock] = ContactBlock(store?.ContactPhone, store?.Hours, store?.ContactEmail),
        };
    }

    /// <summary>Footer line "Customer service: phone (hours) · email"; empty when the store has none of them.</summary>
    private static string ContactBlock(string? phone, string? hours, string? email)
    {
        static string H(string v) => WebUtility.HtmlEncode(v.Trim());
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(phone))
            parts.Add(string.IsNullOrWhiteSpace(hours) ? H(phone) : $"{H(phone)} ({H(hours)})");
        else if (!string.IsNullOrWhiteSpace(hours))
            parts.Add(H(hours));
        if (!string.IsNullOrWhiteSpace(email))
            parts.Add($"<a href=\"mailto:{H(email)}\" style=\"color:#6b7280;\">{H(email)}</a>");
        return parts.Count == 0
            ? string.Empty
            : $"<p style=\"margin:4px 0 0;\">Customer service: {string.Join(" &middot; ", parts)}</p>";
    }
}
