using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Common.Models;

/// <summary>
/// Staff notifications that PHP kept as editable "Manage Email" messages (Low Stock Notification, Review
/// Notification). Sent through the Email Templates entry when it exists, so its subject, body, sender and on/off
/// switch apply; when the template is missing (not seeded yet) the built-in text is sent instead.
/// </summary>
public static class TemplatedStaffEmail
{
    public static async Task SendAsync(
        IApplicationDbContext db,
        IEmailTemplateSender? templates,
        IEmailEnqueuer emails,
        string templateKey,
        IEnumerable<string> recipients,
        IReadOnlyDictionary<string, string> variables,
        string fallbackSubject,
        string fallbackBody,
        CancellationToken ct)
    {
        var to = recipients.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (to.Count == 0) return;

        if (templates is not null)
        {
            var enabled = await db.EmailTemplates.AsNoTracking().Where(t => t.TemplateKey == templateKey)
                .Select(t => (bool?)t.Enabled).FirstOrDefaultAsync(ct);
            if (enabled is not null)
            {
                if (enabled.Value) // PHP status: a switched-off message is not sent
                    foreach (var address in to)
                        await templates.SendAsync(templateKey, address, null, variables, ct);
                return;
            }
        }

        foreach (var address in to)
            await emails.EnqueueAsync(templateKey, address, null, fallbackSubject, fallbackBody,
                NotificationCategory.Transactional, isHtml: true, cancellationToken: ct);
    }

    public static IEnumerable<string> Split(string? list)
        => (list ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
