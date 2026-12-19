using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.FollowupEmails;

/// <summary>
/// One pass of Followup Emails (PHP <c>edreamz:FollowUpEmail</c>, every five minutes): for each active rule inside its
/// start / end dates, finds the carts or orders that are due and sends each one email per rule, logging it so it is
/// never sent twice.
/// <list type="bullet">
/// <item><b>Abandoned cart</b>: a cart with items and an email, idle for the delay but not longer than delay + 36 hours
/// (PHP's look-back, so enabling a rule does not mail every old cart), and no order from that buyer since.</item>
/// <item><b>Order followup</b>: an order placed between delay + 14 days and delay ago.</item>
/// <item><b>Review</b>: a shipped / delivered order in the same window (PHP compared an 8-day delay with a 36-hour
/// look-back, so its review rule never sent; the window here is the followup one).</item>
/// </list>
/// Unsubscribed addresses (marketing suppression list) are skipped. Guest carts need the guest's marketing opt-in.
/// </summary>
public record RunFollowupEmailsCommand : IRequest<FollowupRunResult>;

public record FollowupRunResult(int Rules, int Sent);

public class RunFollowupEmailsCommandHandler : IRequestHandler<RunFollowupEmailsCommand, FollowupRunResult>
{
    private readonly FollowupEmailComposer _composer;
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public RunFollowupEmailsCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, IEmailTemplateSender templates,
        IFollowupLinkTokenService tokens, IStorefrontUrlBuilder urls)
    {
        _db = db;
        _clock = clock;
        _composer = new FollowupEmailComposer(db, templates, tokens, urls);
    }

    public async Task<FollowupRunResult> Handle(RunFollowupEmailsCommand request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var rules = await _db.FollowupRules.AsNoTracking()
            .Where(r => r.IsActive && (r.StartDateUtc == null || r.StartDateUtc <= now) && (r.EndDateUtc == null || r.EndDateUtc >= now))
            .OrderBy(r => r.CreatedOnUtc)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var rule in rules)
        {
            sent += rule.Type switch
            {
                FollowupRuleType.AbandonedCart => await _composer.SendAbandonedCartsAsync(rule, now, ct),
                FollowupRuleType.OrderFollowup => await _composer.SendOrderEmailsAsync(rule, now, review: false, ct),
                FollowupRuleType.Review => await _composer.SendOrderEmailsAsync(rule, now, review: true, ct),
                _ => 0,
            };
        }
        return new FollowupRunResult(rules.Count, sent);
    }
}

/// <summary>Finds due carts / orders for a rule and renders + queues + logs the emails (also used by the test send).</summary>
public class FollowupEmailComposer
{
    public const string CartLinkKind = "cart";
    public const string ReviewLinkKind = "review";
    public static readonly TimeSpan AbandonedLookBack = TimeSpan.FromHours(36);
    public static readonly TimeSpan OrderLookBack = TimeSpan.FromDays(14);
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromDays(30);
    private const int BatchSize = 200;

    private readonly IApplicationDbContext _db;
    private readonly IEmailTemplateSender _templates;
    private readonly IFollowupLinkTokenService _tokens;
    private readonly IStorefrontUrlBuilder _urls;

    public FollowupEmailComposer(IApplicationDbContext db, IEmailTemplateSender templates, IFollowupLinkTokenService tokens,
        IStorefrontUrlBuilder urls)
    {
        _db = db;
        _templates = templates;
        _tokens = tokens;
        _urls = urls;
    }

    // ---------------------------------------------------------------- abandoned carts

    public async Task<int> SendAbandonedCartsAsync(FollowupRule rule, DateTime now, CancellationToken ct)
    {
        var idleUntil = now - rule.Delay;               // idle at least the delay …
        var idleFrom = idleUntil - AbandonedLookBack;   // … but not longer than delay + 36 h
        var ruleId = rule.Id;

        var candidates = await _db.Carts.AsNoTracking()
            .Where(c => !c.IsCheckedOut && c.Items.Any()
                        && (c.CustomerId != null || (c.ContactEmail != null && c.MarketingOptIn))
                        && !_db.FollowupLogs.Any(l => l.RuleId == ruleId && l.CartId == c.Id))
            .Select(c => new
            {
                c.Id,
                c.CustomerId,
                c.ContactEmail,
                CustomerEmail = c.Customer != null && c.Customer.User != null ? c.Customer.User.Email : null,
                FirstName = c.Customer != null ? c.Customer.FirstName : null,
                LastName = c.Customer != null ? c.Customer.LastName : null,
                LastActivity = c.Items.Max(i => i.UpdatedOnUtc) > c.UpdatedOnUtc ? c.Items.Max(i => i.UpdatedOnUtc) : c.UpdatedOnUtc,
            })
            .Where(c => c.LastActivity <= idleUntil && c.LastActivity >= idleFrom)
            .OrderBy(c => c.LastActivity)
            .Take(BatchSize)
            .ToListAsync(ct);
        if (candidates.Count == 0) return 0;

        var sent = 0;
        foreach (var c in candidates)
        {
            var email = (c.CustomerId != null ? c.CustomerEmail : c.ContactEmail)?.Trim();
            if (string.IsNullOrWhiteSpace(email) || await IsSuppressedAsync(email, ct)) continue;

            // Bought since (PHP: no order by that email created after the quote was last updated).
            var normalized = email.ToLowerInvariant();
            var customerId = c.CustomerId;
            var ordered = await _db.Orders.AsNoTracking().AnyAsync(o => o.PlacedOnUtc > c.LastActivity
                && ((customerId != null && o.CustomerId == customerId)
                    || (o.ShippingAddress != null && o.ShippingAddress.Email != null && o.ShippingAddress.Email.ToLower() == normalized)), ct);
            if (ordered) continue;

            var name = c.CustomerId != null
                ? $"{c.FirstName} {c.LastName}".Trim()
                : await GuestNameAsync(normalized, ct);

            var items = await CartItemsAsync(c.Id, ct);
            var cartUrl = _urls.PageUrl("/shop/cart/restore?token=" + Uri.EscapeDataString(_tokens.Generate(CartLinkKind, c.Id, rule.Id, LinkLifetime)));
            var coupon = await MintCouponAsync(rule, ct);
            var vars = Variables(name, coupon?.Code);
            vars["cartItems"] = ItemsHtml(items);
            vars["cartUrl"] = cartUrl;

            if (!await SendAsync(rule, email, name, vars, c.Id, ct)) { DropCoupon(coupon); continue; }
            await LogAsync(rule, email, cartId: c.Id, orderId: null, coupon?.Code, now, ct);
            await _db.SaveChangesAsync(ct);

            // The Abandoned Carts report shows when a recovery email went out. Written directly, not through the
            // change tracker: a tracked edit would stamp the cart's UpdatedOnUtc, which is the shopper's last activity
            // that the next abandoned rule (e.g. a 3-day reminder after a 1-day one) counts its delay from.
            await _db.Carts.Where(x => x.Id == c.Id && x.AbandonmentNotifiedOnUtc == null)
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.AbandonmentNotifiedOnUtc, now), ct);
            sent++;
        }
        return sent;
    }

    // ---------------------------------------------------------------- order followup / review

    public async Task<int> SendOrderEmailsAsync(FollowupRule rule, DateTime now, bool review, CancellationToken ct)
    {
        var placedBefore = now - rule.Delay;
        var placedAfter = placedBefore - OrderLookBack;
        var ruleId = rule.Id;

        var query = _db.Orders.AsNoTracking()
            .Where(o => !o.IsInquiry && o.Status != OrderStatus.Cancelled
                        && o.PlacedOnUtc <= placedBefore && o.PlacedOnUtc >= placedAfter
                        && !_db.FollowupLogs.Any(l => l.RuleId == ruleId && l.OrderId == o.Id));
        if (review)
            query = query.Where(o => o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered);

        var orders = await query
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.PlacedOnUtc,
                o.CustomerId,
                ShipEmail = o.ShippingAddress != null ? o.ShippingAddress.Email : null,
                ShipFirst = o.ShippingAddress != null ? o.ShippingAddress.FirstName : null,
                ShipLast = o.ShippingAddress != null ? o.ShippingAddress.LastName : null,
                CustomerEmail = o.Customer != null && o.Customer.User != null ? o.Customer.User.Email : null,
            })
            .OrderBy(o => o.PlacedOnUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var o in orders)
        {
            var email = (o.ShipEmail ?? o.CustomerEmail)?.Trim();
            if (string.IsNullOrWhiteSpace(email) || await IsSuppressedAsync(email, ct)) continue;

            if (rule.CancelOnNewerOrder)
            {
                // PHP "Order Cancels": a newer order from the same buyer replaces this followup.
                var normalized = email.ToLowerInvariant();
                var customerId = o.CustomerId;
                var newer = await _db.Orders.AsNoTracking().AnyAsync(x => x.PlacedOnUtc > o.PlacedOnUtc && !x.IsInquiry
                    && ((customerId != null && x.CustomerId == customerId)
                        || (x.ShippingAddress != null && x.ShippingAddress.Email != null && x.ShippingAddress.Email.ToLower() == normalized)), ct);
                if (newer) continue;
            }

            var name = $"{o.ShipFirst} {o.ShipLast}".Trim();
            var coupon = await MintCouponAsync(rule, ct);
            var vars = Variables(name, coupon?.Code);
            vars["orderNumber"] = Enc(o.OrderNumber);
            vars["shopUrl"] = _urls.PageUrl("/shop");
            if (review)
            {
                vars["orderItems"] = ItemsHtml(await OrderItemsAsync(o.Id, ct));
                vars["reviewUrl"] = _urls.PageUrl("/shop/review-order?token=" + Uri.EscapeDataString(_tokens.Generate(ReviewLinkKind, o.Id, rule.Id, LinkLifetime)));
            }

            if (!await SendAsync(rule, email, name, vars, o.Id, ct)) { DropCoupon(coupon); continue; }
            await LogAsync(rule, email, cartId: null, orderId: o.Id, coupon?.Code, now, ct);
            await _db.SaveChangesAsync(ct);
            sent++;
        }
        return sent;
    }

    // ---------------------------------------------------------------- test send (PHP FollowupController@testPost)

    /// <summary>Sends the rule's email to <paramref name="email"/> with sample content and the code FAKECOUPONCODE. Nothing is logged.</summary>
    public async Task<bool> SendTestAsync(FollowupRule rule, string email, CancellationToken ct)
    {
        var vars = Variables("Customer", rule.DiscountId is null ? null : "FAKECOUPONCODE");
        switch (rule.Type)
        {
            case FollowupRuleType.AbandonedCart:
                // PHP: three random products.
                var products = await _db.Products.AsNoTracking().Where(p => p.IsPublished)
                    .OrderBy(_ => Guid.NewGuid()).Take(3)
                    .Select(p => new FollowupItem(p.Name, p.Sku, 1,
                        p.Pictures.OrderBy(x => x.DisplayOrder).Select(x => x.Media!.Url).FirstOrDefault()))
                    .ToListAsync(ct);
                vars["cartItems"] = ItemsHtml(products);
                vars["cartUrl"] = _urls.PageUrl("/shop/cart");
                break;
            case FollowupRuleType.Review:
                // PHP: the store's first order.
                var order = await _db.Orders.AsNoTracking().Where(o => !o.IsInquiry).OrderByDescending(o => o.PlacedOnUtc)
                    .Select(o => new { o.Id, o.OrderNumber }).FirstOrDefaultAsync(ct);
                vars["orderNumber"] = Enc(order?.OrderNumber ?? "TEST-1001");
                vars["orderItems"] = order is null ? string.Empty : ItemsHtml(await OrderItemsAsync(order.Id, ct));
                vars["reviewUrl"] = order is null ? _urls.PageUrl("/shop")
                    : _urls.PageUrl("/shop/review-order?token=" + Uri.EscapeDataString(_tokens.Generate(ReviewLinkKind, order.Id, null, TimeSpan.FromDays(2))));
                break;
            default:
                vars["orderNumber"] = "TEST-1001";
                vars["shopUrl"] = _urls.PageUrl("/shop");
                break;
        }
        return await SendAsync(rule, email, "Customer", vars, null, ct);
    }

    // ---------------------------------------------------------------- helpers

    private Task<bool> SendAsync(FollowupRule rule, string email, string? name, Dictionary<string, string> vars, Guid? relatedId, CancellationToken ct)
        => _templates.SendAsync(rule.TemplateKey, email, string.IsNullOrWhiteSpace(name) ? null : name, vars,
            new EmailTemplateSendOptions(
                Subject: rule.Subject,
                FromName: rule.SenderName,
                ReplyToEmail: rule.SenderEmail,
                BccEmail: rule.CopyEmail,
                RelatedEntityId: relatedId), ct);

    private async Task<string> GuestNameAsync(string normalizedEmail, CancellationToken ct)
    {
        var g = await _db.Guests.AsNoTracking().Where(x => x.EmailNormalized == normalizedEmail)
            .Select(x => new { x.FirstName, x.LastName }).FirstOrDefaultAsync(ct);
        return g is null ? string.Empty : $"{g.FirstName} {g.LastName}".Trim();
    }

    private Task<bool> IsSuppressedAsync(string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return _db.MarketingSuppressions.AsNoTracking().AnyAsync(s => s.RecipientEmail.ToLower() == normalized, ct);
    }

    private async Task LogAsync(FollowupRule rule, string email, Guid? cartId, Guid? orderId, string? coupon, DateTime now, CancellationToken ct)
    {
        _db.FollowupLogs.Add(new FollowupLog
        {
            RuleId = rule.Id,
            Type = rule.Type,
            SentOnUtc = now,
            Email = email.Length > 255 ? email[..255] : email,
            CartId = cartId,
            OrderId = orderId,
            CouponCode = coupon,
        });
        await Task.CompletedTask;
    }

    /// <summary>PHP generateCouponCode: prefix + a unique part, one single-use code of the rule's promotion. It is only
    /// staged: saved with the email's log, or dropped by <see cref="DropCoupon"/> when the email is not sent.</summary>
    private async Task<CouponCode?> MintCouponAsync(FollowupRule rule, CancellationToken ct)
    {
        if (rule.DiscountId is not { } discountId) return null;
        var live = await _db.Discounts.AsNoTracking().AnyAsync(d => d.Id == discountId, ct);
        if (!live) return null;

        string code;
        do
        {
            code = (rule.CouponPrefix ?? string.Empty).Trim() + Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant();
        }
        while (await _db.CouponCodes.AnyAsync(c => c.Code == code, ct));

        var coupon = new CouponCode
        {
            Code = code,
            DiscountId = discountId,
            UsageType = CouponUsageType.SingleUse,
            IsActive = true,
        };
        _db.CouponCodes.Add(coupon);
        return coupon;
    }

    /// <summary>The email was not sent (template switched off or missing): the staged code must not be saved by a later email.</summary>
    private void DropCoupon(CouponCode? coupon)
    {
        if (coupon is not null) _db.CouponCodes.Remove(coupon);
    }

    private static Dictionary<string, string> Variables(string? name, string? coupon)
    {
        var greeting = string.IsNullOrWhiteSpace(name) ? "there" : name.Trim();
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["customerName"] = Enc(greeting),
            ["firstName"] = Enc(greeting.Split(' ')[0]),
            ["couponCode"] = Enc(coupon),
            ["couponBlock"] = string.IsNullOrEmpty(coupon) ? string.Empty
                : $"<p style=\"text-align:center;font-size:18px;margin:16px 0;\">Use promo code <strong>{Enc(coupon)}</strong> at checkout.</p>",
            ["cartItems"] = string.Empty,
            ["orderItems"] = string.Empty,
            ["cartUrl"] = string.Empty,
            ["reviewUrl"] = string.Empty,
            ["orderNumber"] = string.Empty,
            ["shopUrl"] = string.Empty,
        };
    }

    public sealed record FollowupItem(string Name, string? Sku, int Quantity, string? ImageUrl);

    private Task<List<FollowupItem>> CartItemsAsync(Guid cartId, CancellationToken ct)
        => _db.CartItems.AsNoTracking().Where(i => i.CartId == cartId).OrderBy(i => i.CreatedOnUtc)
            .Select(i => new FollowupItem(
                _db.Products.Where(p => p.Id == i.ProductId).Select(p => p.Name).FirstOrDefault() ?? string.Empty,
                _db.ProductVariants.Where(v => v.Id == i.ProductVariantId).Select(v => v.Sku).FirstOrDefault()
                    ?? _db.Products.Where(p => p.Id == i.ProductId).Select(p => p.Sku).FirstOrDefault(),
                i.Quantity,
                _db.ProductPictures.Where(p => p.ProductId == i.ProductId).OrderBy(p => p.DisplayOrder).Select(p => p.Media!.Url).FirstOrDefault()))
            .ToListAsync(ct);

    private Task<List<FollowupItem>> OrderItemsAsync(Guid orderId, CancellationToken ct)
        => _db.OrderLineItems.AsNoTracking().Where(l => l.OrderId == orderId).OrderByDescending(l => l.UnitPrice)
            .Select(l => new FollowupItem(l.ProductName, l.Sku, l.Quantity,
                _db.ProductPictures.Where(p => p.ProductId == l.ProductId).OrderBy(p => p.DisplayOrder).Select(p => p.Media!.Url).FirstOrDefault()))
            .ToListAsync(ct);

    private string ItemsHtml(IEnumerable<FollowupItem> items)
    {
        var rows = string.Concat(items.Select(i =>
        {
            var img = string.IsNullOrWhiteSpace(i.ImageUrl) ? string.Empty
                : $"<td width=\"90\" style=\"padding:10px 12px 10px 0;vertical-align:top;\"><img src=\"{Enc(Absolute(i.ImageUrl))}\" width=\"80\" alt=\"\" style=\"display:block;max-width:80px;border:0;\"></td>";
            var sku = string.IsNullOrWhiteSpace(i.Sku) ? string.Empty : $"Item #: {Enc(i.Sku)} · ";
            return $"<tr>{img}<td style=\"padding:10px 0;border-bottom:1px solid #eeeeee;vertical-align:top;\"><strong>{Enc(i.Name)}</strong><br>" +
                   $"<span style=\"color:#6b7280;\">{sku}Qty {i.Quantity.ToString(CultureInfo.InvariantCulture)}</span></td></tr>";
        }));
        return rows.Length == 0 ? string.Empty
            : $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-collapse:collapse;margin:12px 0;\">{rows}</table>";
    }

    private string Absolute(string url)
        => url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? url : _urls.PageUrl(url);

    private static string Enc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
}
