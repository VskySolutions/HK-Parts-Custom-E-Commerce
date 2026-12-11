using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Newsletter;

/// <summary>
/// Public storefront newsletter subscribe (WO-56). <b>Single opt-in</b>: a new or previously-unsubscribed
/// email becomes <see cref="NewsletterSubscriptionStatus.Subscribed"/> immediately (no confirmation link).
/// Idempotent — an already-subscribed email returns success without creating a duplicate or re-sending the
/// welcome email, and this handler never throws for an existing subscriber. Protected by the optional
/// reCAPTCHA <see cref="RecaptchaFormType.Newsletter"/> hook (a no-op when reCAPTCHA is unconfigured).
/// </summary>
public record SubscribeCommand(string Email, string? Source = null, string? RecaptchaToken = null)
    : IRequest<SubscribeResultDto>;

public class SubscribeCommandValidator : AbstractValidator<SubscribeCommand>
{
    public SubscribeCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(256).EmailAddress();
        RuleFor(x => x.Source).MaximumLength(100);
    }
}

public class SubscribeCommandHandler : IRequestHandler<SubscribeCommand, SubscribeResultDto>
{
    // Seeded Marketing template (DefaultEmailTemplates), editable under admin → Email Templates. Rendered with the
    // branded HTML shell + unsubscribe link; a disabled template means the admin turned the welcome email off.
    private const string WelcomeTemplateKey = "newsletter.welcome";

    private readonly IApplicationDbContext _db;
    private readonly IRecaptchaVerifier _recaptcha;
    private readonly IEmailEnqueuer _emails;
    private readonly IEmailTemplateSender _templates;
    private readonly IDateTimeProvider _clock;

    public SubscribeCommandHandler(
        IApplicationDbContext db,
        IRecaptchaVerifier recaptcha,
        IEmailEnqueuer emails,
        IEmailTemplateSender templates,
        IDateTimeProvider clock)
    {
        _db = db;
        _recaptcha = recaptcha;
        _emails = emails;
        _templates = templates;
        _clock = clock;
    }

    public async Task<SubscribeResultDto> Handle(SubscribeCommand request, CancellationToken cancellationToken)
    {
        await _recaptcha.VerifyOrThrowAsync(RecaptchaFormType.Newsletter, request.RecaptchaToken, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var source = string.IsNullOrWhiteSpace(request.Source) ? null : request.Source.Trim();
        var now = _clock.UtcNow;

        var existing = await _db.CMSNewsletterSubscriptions
            .FirstOrDefaultAsync(s => s.Email == email, cancellationToken);

        // Already actively subscribed -> idempotent no-op: no duplicate row, no repeat email, no error.
        if (existing is { Status: NewsletterSubscriptionStatus.Subscribed })
        {
            return new SubscribeResultDto
            {
                Email = email,
                Status = NewsletterSubscriptionStatus.Subscribed,
                AlreadySubscribed = true,
                Message = "You're already subscribed to our newsletter.",
            };
        }

        if (existing is not null)
        {
            // Re-activate a previously Unsubscribed (or Pending) row.
            existing.Status = NewsletterSubscriptionStatus.Subscribed;
            existing.ConfirmedOnUtc = now;
            existing.UnsubscribedOnUtc = null;
            if (source is not null)
                existing.Source = source;
        }
        else
        {
            existing = new CMSNewsletterSubscription
            {
                Email = email,
                Status = NewsletterSubscriptionStatus.Subscribed,
                ConfirmedOnUtc = now,
                Source = source,
            };
            _db.CMSNewsletterSubscriptions.Add(existing);
        }

        // Subscribing is an explicit opt-in: lift an earlier unsubscribe's marketing suppression, or the dispatch
        // worker marks this welcome email (and every later newsletter) Suppressed and never sends it.
        var suppressions = await _db.MarketingSuppressions
            .Where(m => m.RecipientEmail == email)
            .ToListAsync(cancellationToken);
        if (suppressions.Count > 0)
            _db.MarketingSuppressions.RemoveRange(suppressions);

        await _db.SaveChangesAsync(cancellationToken);

        // Welcome email from the "Newsletter Welcome" template. Only when the template row is missing altogether
        // (an install seeded before it existed) is the plain inline text queued instead.
        var templateExists = await _db.EmailTemplates.AsNoTracking()
            .AnyAsync(t => t.TemplateKey == WelcomeTemplateKey, cancellationToken);
        if (templateExists)
        {
            await _templates.SendAsync(WelcomeTemplateKey, email, null,
                new Dictionary<string, string> { ["customerName"] = "there" }, cancellationToken);
        }
        else
        {
            await _emails.EnqueueAsync(
                WelcomeTemplateKey,
                email,
                null,
                "You're subscribed to our newsletter",
                "Thanks for subscribing! You'll now receive our latest news, offers and product updates.\n\n" +
                "If you didn't request this, you can unsubscribe at any time using the link in our emails.",
                NotificationCategory.Marketing,
                cancellationToken: cancellationToken);
        }

        return new SubscribeResultDto
        {
            Email = email,
            Status = NewsletterSubscriptionStatus.Subscribed,
            AlreadySubscribed = false,
            Message = "Thanks for subscribing!",
        };
    }
}
