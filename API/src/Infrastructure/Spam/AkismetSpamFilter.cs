using System.Text.Json;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Spam;
using HKPartsEcommerce.Domain.Entities;
using ValidationException = HKPartsEcommerce.Application.Common.Exceptions.ValidationException;

namespace HKPartsEcommerce.Infrastructure.Spam;

/// <summary>
/// Spam filter (PHP spam-protect <c>Akismet::checkSpam</c>). Order of checks, like PHP:
/// <list type="number">
/// <item>Off → pass.</item>
/// <item>Same email + IP already blocked within the duplicate window (default 1 minute) → block.</item>
/// <item>Akismet <c>comment-check</c> says "true" → block and log.</item>
/// </list>
/// Unlike PHP (which treated an unreachable Akismet as spam), an Akismet error or a missing key fails open:
/// the form goes through and a warning is logged.
/// </summary>
public class AkismetSpamFilter : ISpamFilter
{
    public const string HttpClientName = "akismet";
    private const string UserAgent = "HKPartsEcommerce/1.0 | Akismet/3.1.7";

    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly ICredentialVault _vault;
    private readonly IHttpClientFactory _http;
    private readonly IHttpContextAccessor _context;
    private readonly IConfiguration _config;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<AkismetSpamFilter> _log;

    public AkismetSpamFilter(IApplicationDbContext db, ISettingsService settings, ICredentialVault vault, IHttpClientFactory http,
        IHttpContextAccessor context, IConfiguration config, IDateTimeProvider clock, ILogger<AkismetSpamFilter> log)
    {
        _db = db;
        _settings = settings;
        _vault = vault;
        _http = http;
        _context = context;
        _config = config;
        _clock = clock;
        _log = log;
    }

    public async Task EnsureNotSpamAsync(SpamCheckRequest request, CancellationToken ct = default)
    {
        var s = await SpamFilterSettings.ReadAsync(_settings, _vault, ct);
        if (!s.Enabled || !s.Forms.Contains(request.FormType, StringComparer.OrdinalIgnoreCase))
            return;

        var http = _context.HttpContext;
        var ip = http?.Connection.RemoteIpAddress?.ToString();
        var email = request.Email?.Trim();
        var now = _clock.UtcNow;

        if (!string.IsNullOrEmpty(email) && s.DuplicateWindowMinutes > 0)
        {
            var since = now.AddMinutes(-s.DuplicateWindowMinutes);
            var recent = await _db.SpamLogEntries.AsNoTracking()
                .AnyAsync(e => e.Email == email && e.IpAddress == ip && e.CreatedOnUtc >= since, ct);
            if (recent)
                await BlockAsync(request, ip, email, "duplicate", now, ct);
        }

        if (string.IsNullOrWhiteSpace(s.ApiKey))
        {
            _log.LogWarning("Spam filter is on but no Akismet API key is set; {Form} submission allowed.", request.FormType);
            return;
        }

        bool? isSpam;
        try
        {
            isSpam = await CheckAkismetAsync(s.ApiKey!, request, ip, http, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.LogWarning(ex, "Akismet check failed; {Form} submission allowed.", request.FormType);
            return;
        }

        if (isSpam == true)
            await BlockAsync(request, ip, email, "akismet", now, ct);
    }

    /// <summary>Akismet <c>verify-key</c>: true when the key is valid for the site URL.</summary>
    public async Task<bool> VerifyKeyAsync(string apiKey, CancellationToken ct = default)
    {
        var client = _http.CreateClient(HttpClientName);
        using var msg = new HttpRequestMessage(HttpMethod.Post, "https://rest.akismet.com/1.1/verify-key")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["key"] = apiKey, ["blog"] = SiteUrl() }),
        };
        msg.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        using var res = await client.SendAsync(msg, ct);
        var body = (await res.Content.ReadAsStringAsync(ct)).Trim();
        return res.IsSuccessStatusCode && body == "valid";
    }

    private async Task<bool?> CheckAkismetAsync(string key, SpamCheckRequest r, string? ip, HttpContext? http, CancellationToken ct)
    {
        var site = SiteUrl();
        var referrer = http?.Request.Headers.Referer.ToString();
        var form = new Dictionary<string, string>
        {
            ["blog"] = site,
            ["user_ip"] = ip ?? string.Empty,
            ["user_agent"] = http?.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : "unknown",
            ["referrer"] = string.IsNullOrEmpty(referrer) ? site : referrer,
            ["permalink"] = string.IsNullOrEmpty(referrer) ? site : referrer,
            ["comment_type"] = r.FormType == "contact-us" ? "contact-form" : r.FormType == "register" || r.FormType == "checkout-register" ? "signup" : r.FormType,
            ["comment_author"] = r.Name ?? string.Empty,
            ["comment_author_email"] = r.Email ?? string.Empty,
            ["comment_content"] = r.Content ?? string.Empty,
            ["comment_date_gmt"] = _clock.UtcNow.ToString("o"),
            ["blog_lang"] = "en",
        };

        var client = _http.CreateClient(HttpClientName);
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"https://{Uri.EscapeDataString(key)}.rest.akismet.com/1.1/comment-check")
        {
            Content = new FormUrlEncodedContent(form),
        };
        msg.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        using var res = await client.SendAsync(msg, ct);
        var body = (await res.Content.ReadAsStringAsync(ct)).Trim();
        if (!res.IsSuccessStatusCode || body is not ("true" or "false"))
        {
            _log.LogWarning("Akismet returned {Status} '{Body}'; submission allowed.", (int)res.StatusCode, body.Length > 200 ? body[..200] : body);
            return null;
        }
        return body == "true";
    }

    private async Task BlockAsync(SpamCheckRequest r, string? ip, string? email, string reason, DateTime now, CancellationToken ct)
    {
        _db.SpamLogEntries.Add(new SpamLogEntry
        {
            IpAddress = ip,
            Email = email,
            FormType = r.FormType,
            Reason = reason,
            ContentJson = JsonSerializer.Serialize(r.Fields),
            CreatedOnUtc = now,
        });
        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Spam filter blocked a {Form} submission ({Reason}) from {Ip}.", r.FormType, reason, ip);
        throw new ValidationException(new[]
        {
            new ValidationFailure("spam", "Your submission could not be accepted. Please try again later or contact us by phone."),
        });
    }

    private string SiteUrl() => (_config["Storefront:PublicBaseUrl"] ?? "http://localhost").TrimEnd('/');
}
