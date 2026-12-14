using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Settings;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.ProductReviews;

/// <summary>
/// Catalog Config "Send New Review Notifications": emails the configured address(es) about a new review. The
/// message is the editable Email Templates entry <c>review.new-notification</c> (PHP Manage Email "Review
/// Notification"); without it the built-in text is sent.
/// </summary>
public static class ReviewNotifications
{
    public const string TemplateKey = "review.new-notification";

    public static async Task NotifyStaffAsync(IApplicationDbContext db, ISettingsService settings, IEmailTemplateSender? templates,
        IEmailEnqueuer emails, string productName, ProductReview review, CancellationToken ct)
    {
        if (!await CatalogSettingsReader.GetBoolAsync(settings, CatalogSettingKeys.ReviewNotify, false, ct))
            return;
        if (await settings.GetValueAsync(CatalogSettingKeys.ReviewNotifyEmail, ct) is not { Length: > 0 } to)
            return;

        static string enc(string? s) => System.Net.WebUtility.HtmlEncode(s ?? string.Empty);
        var body = $"<p>A new {review.Rating}-star review was submitted for <strong>{enc(productName)}</strong> by {enc(review.ReviewerName)}.</p>"
            + (review.Title is null ? string.Empty : $"<p><strong>{enc(review.Title)}</strong></p>")
            + $"<p>{enc(review.Body)}</p><p>Status: {review.Status}</p>";
        var variables = new Dictionary<string, string>
        {
            ["productName"] = enc(productName),
            ["rating"] = review.Rating.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["reviewerName"] = enc(review.ReviewerName),
            ["reviewTitle"] = enc(review.Title),
            ["reviewBody"] = enc(review.Body),
            ["reviewStatus"] = review.Status.ToString(),
        };
        await TemplatedStaffEmail.SendAsync(db, templates, emails, TemplateKey, TemplatedStaffEmail.Split(to), variables,
            $"New product review: {productName}", body, ct);
    }
}
