using System.Net;
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;
using ValidationException = HKPartsEcommerce.Application.Common.Exceptions.ValidationException;

namespace HKPartsEcommerce.Application.Features.Seo;

/// <summary>
/// The SEO tab's "Generate" button (PHP core AiController@ajaxMeta): strips the HTML from the name, summary
/// and body, keeps the first 1,000 characters, and asks the AI provider for a meta title + description.
/// Like PHP it needs at least 150 characters of content to work from.
/// </summary>
public record GenerateSeoMetaCommand(string? Name, string? Summary, string? Body) : IRequest<AiMetaResult>;

public class GenerateSeoMetaCommandValidator : AbstractValidator<GenerateSeoMetaCommand>
{
    public GenerateSeoMetaCommandValidator()
    {
        RuleFor(x => x.Name).MaximumLength(1000);
    }
}

public class GenerateSeoMetaCommandHandler : IRequestHandler<GenerateSeoMetaCommand, AiMetaResult>
{
    public const int MinContentLength = 150;
    public const int MaxContentLength = 1000;

    private readonly IAiMetaGenerator _ai;
    public GenerateSeoMetaCommandHandler(IAiMetaGenerator ai) => _ai = ai;

    public Task<AiMetaResult> Handle(GenerateSeoMetaCommand request, CancellationToken ct)
    {
        // Same order as PHP: name, body, summary.
        var text = string.Join(' ', new[] { request.Name, request.Body, request.Summary }.Select(PlainText).Where(s => s.Length > 0));
        if (text.Length > MaxContentLength) text = text[..MaxContentLength];

        if (text.Length < MinContentLength)
            throw new ValidationException(new[]
            {
                new ValidationFailure("Body", $"Add more content first: generating needs at least {MinContentLength} characters of name, summary and body text (there are {text.Length})."),
            });

        return _ai.GenerateAsync(text, ct);
    }

    internal static string PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;
        var s = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        s = Regex.Replace(s, "<[^>]+>", " ");
        s = WebUtility.HtmlDecode(s);
        return Regex.Replace(s, @"\s+", " ").Trim();
    }
}
