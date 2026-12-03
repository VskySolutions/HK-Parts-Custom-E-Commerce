namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Visitor cookies of the current request: the real <c>Cookie</c> header merged with <c>X-Storefront-Cookies</c>,
/// which the storefront SPA fills from <c>document.cookie</c> because its cross-origin API calls carry no cookies.
/// Used by checks such as component security (PHP Classes/RestrictedFiles). Empty outside an HTTP request.
/// </summary>
public interface IRequestCookies
{
    IReadOnlyDictionary<string, string> All { get; }
}
