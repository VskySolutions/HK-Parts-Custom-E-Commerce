using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// Settings → Global → General Contact for website notifications to staff (PHP sent "New Contact Form Submitted",
/// "New Media Comment Submitted" … to <c>contact_to_email</c>). Falls back to the first enabled store's
/// notification / contact email when the setting is blank.
/// </summary>
public static class GlobalContact
{
    public sealed record Recipients(IReadOnlyList<string> Emails, string? Name);

    public static async Task<Recipients> StaffRecipientsAsync(ISystemSettingsService settings, IApplicationDbContext db, CancellationToken ct)
    {
        var all = await settings.GetAllAsync(null, ct);
        all.TryGetValue(GlobalSettingCodes.ContactToEmail, out var raw);
        all.TryGetValue(GlobalSettingCodes.ContactFromName, out var fromName);
        string? storeName = null;

        if (string.IsNullOrWhiteSpace(raw))
        {
            var store = await db.Stores.AsNoTracking().Where(s => s.IsEnabled).OrderBy(s => s.CreatedOnUtc)
                .Select(s => new { s.Name, s.NotificationEmail, s.ContactEmail }).FirstOrDefaultAsync(ct);
            raw = store is null ? null : string.IsNullOrWhiteSpace(store.NotificationEmail) ? store.ContactEmail : store.NotificationEmail;
            storeName = store?.Name;
        }

        var emails = Split(raw);
        return new Recipients(emails, string.IsNullOrWhiteSpace(fromName) ? storeName : fromName.Trim());
    }

    public static IReadOnlyList<string> Split(string? raw)
        => (raw ?? string.Empty)
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(e => e.Contains('@'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
