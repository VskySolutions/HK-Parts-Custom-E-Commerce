using Microsoft.AspNetCore.Http;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Storefront;

/// <inheritdoc cref="IRequestCookies" />
public class RequestCookies : IRequestCookies
{
    public const string HeaderName = "X-Storefront-Cookies";

    private readonly IHttpContextAccessor _http;
    private IReadOnlyDictionary<string, string>? _all;

    public RequestCookies(IHttpContextAccessor http) => _http = http;

    public IReadOnlyDictionary<string, string> All => _all ??= Read();

    private IReadOnlyDictionary<string, string> Read()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var request = _http.HttpContext?.Request;
        if (request is null) return result;

        // document.cookie format: "a=1; b=2" (values may be URI-encoded by the page that set them).
        var header = request.Headers[HeaderName].ToString();
        if (header.Length > 8192) header = header[..8192];
        foreach (var part in header.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = part.IndexOf('=');
            if (eq <= 0) continue;
            result[part[..eq].Trim()] = Uri.UnescapeDataString(part[(eq + 1)..].Trim());
        }
        // Real cookies win over the header copy.
        foreach (var (k, v) in request.Cookies) result[k] = v;
        return result;
    }
}
