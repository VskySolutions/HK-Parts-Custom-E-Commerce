using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Interfaces;
using ValidationException = HKPartsEcommerce.Application.Common.Exceptions.ValidationException;

namespace HKPartsEcommerce.Infrastructure.Ai;

/// <summary>
/// OpenAI implementation of <see cref="IAiMetaGenerator"/> (PHP core <c>OpenAI::generateMeta</c>, model
/// gpt-4.1-mini, title ≤ 55 / description ≤ 155 characters). Uses Chat Completions in JSON mode instead of
/// PHP's "Meta Title:" text parsing, so the answer always splits cleanly.
/// </summary>
public class OpenAiMetaGenerator : IAiMetaGenerator
{
    public const string HttpClientName = "openai";
    public const string DefaultBaseUrl = "https://api.openai.com/v1";
    public const string DefaultModel = "gpt-4.1-mini";
    private const int TitleMax = 60, DescriptionMax = 160;

    private const string SystemPrompt =
        "You are a skilled SEO assistant. Given the page text, write the most relevant meta title (not to exceed 55 characters) " +
        "and meta description (not to exceed 155 characters). Reply with JSON only: {\"title\": \"...\", \"description\": \"...\"}.";

    private readonly ICredentialVault _vault;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<OpenAiMetaGenerator> _log;

    public OpenAiMetaGenerator(ICredentialVault vault, IHttpClientFactory http, ILogger<OpenAiMetaGenerator> log)
    {
        _vault = vault;
        _http = http;
        _log = log;
    }

    public async Task<AiMetaResult> GenerateAsync(string content, CancellationToken cancellationToken = default)
    {
        var credential = await _vault.GetResolvedCredentialAsync("openai", cancellationToken)
            ?? throw Fail("AI isn't set up. Add an OpenAI API key under Store setup → Integrations → AI → OpenAI and turn it on.");

        string apiKey, model;
        using (var doc = JsonDocument.Parse(credential.Value))
        {
            apiKey = doc.RootElement.TryGetProperty("apiKey", out var k) ? k.GetString() ?? "" : "";
            var m = doc.RootElement.TryGetProperty("model", out var mm) ? mm.GetString() : null;
            model = string.IsNullOrWhiteSpace(m) ? DefaultModel : m!;
        }
        var baseUrl = (string.IsNullOrWhiteSpace(credential.BaseUrl) ? DefaultBaseUrl : credential.BaseUrl!).TrimEnd('/');

        var client = _http.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/chat/completions")
        {
            Content = JsonContent.Create(new
            {
                model,
                temperature = 0.4,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = SystemPrompt },
                    new { role = "user", content },
                },
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.LogWarning(ex, "OpenAI meta generation request failed");
            throw Fail("Couldn't reach OpenAI. Try again in a moment.");
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _log.LogWarning("OpenAI meta generation returned {Status}: {Body}", (int)response.StatusCode, body);
                throw Fail($"OpenAI returned an error ({(int)response.StatusCode}): {ErrorMessage(body) ?? response.ReasonPhrase}");
            }

            try
            {
                using var doc = JsonDocument.Parse(body);
                var text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "{}";
                using var meta = JsonDocument.Parse(text);
                var title = meta.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
                var description = meta.RootElement.TryGetProperty("description", out var d) ? d.GetString() : null;
                return new AiMetaResult(Clip(title, TitleMax), Clip(description, DescriptionMax));
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                _log.LogWarning(ex, "Unexpected OpenAI meta generation response: {Body}", body);
                throw Fail("OpenAI's answer couldn't be read. Try again.");
            }
        }
    }

    private static string Clip(string? s, int max)
    {
        var v = (s ?? string.Empty).Trim().Trim('"').Trim();
        return v.Length <= max ? v : v[..max].TrimEnd();
    }

    private static string? ErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m) ? m.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ValidationException Fail(string message)
        => new(new[] { new ValidationFailure("Ai", message) });
}
