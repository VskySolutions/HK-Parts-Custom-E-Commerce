namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Renders a stored, admin-editable email template (by <c>TemplateKey</c>) with the given variables
/// (plus tenant branding tokens) and enqueues it for delivery. This is how ALL transactional/marketing
/// notifications should be sent, so template edits in the admin UI take effect for real emails.
/// </summary>
public interface IEmailTemplateSender
{
    /// <summary>
    /// Renders the <paramref name="templateKey"/> template and queues it to <paramref name="recipientEmail"/>.
    /// Returns false (and sends nothing) when the recipient is blank or the template is missing/disabled.
    /// </summary>
    Task<bool> SendAsync(
        string templateKey,
        string recipientEmail,
        string? recipientName,
        IReadOnlyDictionary<string, string> variables,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// As above, with per-send overrides (Followup Emails: the rule's subject, sender and copy address). Implementations
    /// that predate the options fall back to the plain overload.
    /// </summary>
    Task<bool> SendAsync(
        string templateKey,
        string recipientEmail,
        string? recipientName,
        IReadOnlyDictionary<string, string> variables,
        EmailTemplateSendOptions? options,
        CancellationToken cancellationToken = default)
        => SendAsync(templateKey, recipientEmail, recipientName, variables, cancellationToken);
}

/// <summary>
/// Per-send overrides for <see cref="IEmailTemplateSender"/>. Blank values fall back to the template (its From Name /
/// From Email, PHP Manage Email) and then to the SMTP account. The From address itself is always the SMTP account's:
/// a sender email is used as the Reply-To so replies reach it without failing the mail server's sender checks.
/// </summary>
public sealed record EmailTemplateSendOptions(
    string? Subject = null,
    string? FromName = null,
    string? ReplyToEmail = null,
    string? BccEmail = null,
    Guid? RelatedEntityId = null);
