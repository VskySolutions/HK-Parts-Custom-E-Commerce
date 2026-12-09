namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Writes an SEO meta title and description from a piece of content with the configured AI provider
/// (OpenAI). PHP parity: core <c>OpenAI::generateMeta</c> behind the admin SEO "Generate" button.
/// </summary>
public interface IAiMetaGenerator
{
    /// <summary>Throws a ValidationException with a readable message when AI isn't configured or the call fails.</summary>
    Task<AiMetaResult> GenerateAsync(string content, CancellationToken cancellationToken = default);
}

public record AiMetaResult(string Title, string Description);
