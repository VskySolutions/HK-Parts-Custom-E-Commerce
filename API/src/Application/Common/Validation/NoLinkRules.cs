using System.Text.RegularExpressions;
using FluentValidation;

namespace HKPartsEcommerce.Application.Common.Validation;

/// <summary>
/// Blocks links and markup in public-form fields that end up in outgoing emails (names, company, address lines,
/// PO number). Spam bots place cheap orders (check / money order, PO) with a phishing link as the buyer's name
/// and a victim's address as the email, so the store's own order-confirmation email delivers the link
/// ("Dear Please review your order https://is.gd/…"). No real name, street, city or PO number contains a URL,
/// so rejecting them costs genuine buyers nothing. Apply via <c>RuleFor(x =&gt; x.FirstName).NoLinks()</c>.
/// </summary>
public static partial class NoLinkRules
{
    public const string Message = "{PropertyName} cannot contain links or web addresses.";
    public const string MarkupMessage = "{PropertyName} cannot contain the characters < or >.";

    /// <summary>
    /// A scheme ("http://", "hxxp://", any "x://"), "www.", or a host on a TLD spammers actually use followed by a
    /// path or the end of the word ("is.gd/uAfr5M", "bit.ly", "evil.com"). The TLD list deliberately leaves out
    /// short words that occur in real addresses after an abbreviation ("St.Paul", "Ft.Myers", "Mt.Vernon").
    /// </summary>
    [GeneratedRegex(
        @"[a-z][a-z0-9+.\-]*://|\bwww\.|\b[a-z0-9\-]+\.(com|net|org|info|biz|io|ly|gd|gl|cc|tk|ml|ga|cf|gq|ru|cn|xyz|top|site|online|link|click|shop|store|live|app|dev|icu|buzz|club|vip|win|bid|loan|sbs|cfd|rest|lat|cyou)(?![a-z0-9])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();

    /// <summary>True when the text contains something that reads as a URL or bare web address.</summary>
    public static bool ContainsLink(string? value) =>
        !string.IsNullOrWhiteSpace(value) && LinkPattern().IsMatch(value);

    /// <summary>True when the text contains HTML angle brackets.</summary>
    public static bool ContainsMarkup(string? value) =>
        !string.IsNullOrEmpty(value) && (value.Contains('<') || value.Contains('>'));

    /// <summary>
    /// Rejects URLs / web addresses and HTML angle brackets. Null and blank pass (pair with NotEmpty when required).
    /// Generic over the property type only so it binds to both <c>string</c> and <c>string?</c> without nullability
    /// warnings; a non-string property always passes.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> NoLinks<T, TProperty>(this IRuleBuilder<T, TProperty> rule) =>
        rule.Must(v => !ContainsLink(v as string)).WithMessage(Message)
            .Must(v => !ContainsMarkup(v as string)).WithMessage(MarkupMessage);
}
