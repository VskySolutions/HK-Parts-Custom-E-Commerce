namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// A storefront form submission to screen for spam (PHP spam-protect <c>FilterSpam::runFilter</c>).
/// <paramref name="Fields"/> is what gets logged when blocked — never pass passwords.
/// </summary>
public sealed record SpamCheckRequest(
    string FormType,
    string? Email,
    string? Name,
    string? Content,
    IReadOnlyDictionary<string, string?> Fields);

/// <summary>
/// Screens storefront submissions (Tools → Spam Filter). When the filter is off it always passes. A blocked
/// submission is written to the spam log and a 400 validation error is thrown so the form shows a message.
/// </summary>
public interface ISpamFilter
{
    /// <summary>Throws <c>ValidationException</c> when the submission is spam; otherwise returns.</summary>
    Task EnsureNotSpamAsync(SpamCheckRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks an Akismet API key against the store URL (Akismet verify-key).</summary>
    Task<bool> VerifyKeyAsync(string apiKey, CancellationToken cancellationToken = default);
}
