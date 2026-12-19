using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.FollowupEmails;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Persistence;
using HKPartsEcommerce.Infrastructure.Storefront;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Customers;

/// <summary>Followup Emails (PHP edreamz:FollowUpEmail): abandoned cart, order followup, review request, cart link, review page.</summary>
public class FollowupEmailTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private readonly IFollowupLinkTokenService _tokens = new FollowupLinkTokenService(new EphemeralDataProtectionProvider());
    private readonly RecordingTemplates _templates = new();

    private async Task<FollowupRunResult> RunAsync(AppDbContext db, DateTime? at = null)
        => await new RunFollowupEmailsCommandHandler(db, new FixedClock(at ?? Now), _templates, _tokens, new FakeUrlBuilder())
            .Handle(new RunFollowupEmailsCommand(), default);

    private static FollowupRule Rule(FollowupRuleType type, int days, string template, Action<FollowupRule>? configure = null)
    {
        var rule = new FollowupRule { Name = $"{type} rule", Type = type, SendDays = days, TemplateKey = template, IsActive = true };
        configure?.Invoke(rule);
        return rule;
    }

    private async Task<Guid> SeedCustomerAsync(string email)
    {
        await using var db = NewContext();
        var user = new User { Username = email, Email = email, PasswordHash = "x", EmailVerified = true, IsActive = true,
            Customer = new Customer { FirstName = "Pat", LastName = "Buyer" } };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Customer!.Id;
    }

    /// <summary>A cart with one item whose last change was <paramref name="lastActivity"/>.</summary>
    private async Task<Guid> SeedCartAsync(Guid productId, DateTime lastActivity, Guid? customerId = null, string? guestEmail = null, bool optIn = true)
    {
        await using var db = NewContext();
        var cart = new Domain.Entities.Cart
        {
            CustomerId = customerId,
            SessionId = customerId is null ? "sess-" + Guid.NewGuid().ToString("N") : null,
            ContactEmail = guestEmail,
            MarketingOptIn = optIn,
        };
        cart.Items.Add(new CartItem { ProductId = productId, Quantity = 2, UnitPrice = 10m });
        db.Carts.Add(cart);
        await db.SaveChangesAsync();
        await db.Carts.Where(c => c.Id == cart.Id).ExecuteUpdateAsync(u => u.SetProperty(c => c.UpdatedOnUtc, lastActivity));
        await db.CartItems.Where(i => i.CartId == cart.Id).ExecuteUpdateAsync(u => u.SetProperty(i => i.UpdatedOnUtc, lastActivity));
        return cart.Id;
    }

    private async Task<Guid> SeedOrderAsync(Guid productId, DateTime placed, OrderStatus status, string email, Guid? customerId = null)
    {
        await using var db = NewContext();
        var order = new Order
        {
            OrderNumber = "F-" + Guid.NewGuid().ToString("N")[..8],
            PlacedOnUtc = placed,
            Status = status,
            CustomerId = customerId,
            ShippingAddress = new Address { FirstName = "Sam", LastName = "Guest", AddressLine1 = "1 Main", City = "Town", PostalCode = "12345", CountryCode = "US", Email = email },
        };
        order.Lines.Add(new OrderLineItem { ProductId = productId, ProductName = "Widget", Sku = "W-1", Quantity = 1, UnitPrice = 25m });
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order.Id;
    }

    [Fact]
    public async Task Abandoned_cart_gets_one_email_with_its_own_coupon_and_rule_sender()
    {
        var productId = SeedProduct(p => p.Name = "Rifle Scope");
        var customerId = await SeedCustomerAsync("pat@test.com");
        var cartId = await SeedCartAsync(productId, Now.AddHours(-30), customerId);

        await using (var db = NewContext())
        {
            var discount = new Discount { Name = "Come back 10%", RequiresCoupon = true, Value = 10, IsActive = true };
            db.Discounts.Add(discount);
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart", r =>
            {
                r.DiscountId = discount.Id;
                r.CouponPrefix = "BACK-";
                r.Subject = "Forgot something?";
                r.SenderName = "HK Parts";
                r.SenderEmail = "sales@hk.test";
                r.CopyEmail = "copy@hk.test";
            }));
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            Assert.Equal(1, (await RunAsync(db)).Sent);
            Assert.Equal(0, (await RunAsync(db)).Sent); // logged: never twice
        }

        var sent = Assert.Single(_templates.Sent);
        Assert.Equal("followup.abandoned-cart", sent.Key);
        Assert.Equal("pat@test.com", sent.To);
        Assert.Equal("Forgot something?", sent.Options!.Subject);
        Assert.Equal("HK Parts", sent.Options.FromName);
        Assert.Equal("sales@hk.test", sent.Options.ReplyToEmail);
        Assert.Equal("copy@hk.test", sent.Options.BccEmail);
        Assert.Contains("Rifle Scope", sent.Vars["cartItems"]);
        Assert.StartsWith("/shop/cart/restore?token=", sent.Vars["cartUrl"]);
        Assert.StartsWith("BACK-", sent.Vars["couponCode"]);

        await using (var db = NewContext())
        {
            var log = await db.FollowupLogs.SingleAsync();
            Assert.Equal(cartId, log.CartId);
            Assert.Equal(sent.Vars["couponCode"], log.CouponCode);
            var code = await db.CouponCodes.SingleAsync(c => c.Code == log.CouponCode);
            Assert.Equal(CouponUsageType.SingleUse, code.UsageType);
            Assert.NotNull((await db.Carts.SingleAsync(c => c.Id == cartId)).AbandonmentNotifiedOnUtc);
        }
    }

    [Fact]
    public async Task Abandoned_cart_skips_unsubscribed_ordered_too_old_and_not_opted_in()
    {
        var productId = SeedProduct();
        await SeedCartAsync(productId, Now.AddHours(-30), guestEmail: "gone@test.com");          // unsubscribed
        var buyer = await SeedCustomerAsync("bought@test.com");
        await SeedCartAsync(productId, Now.AddHours(-30), buyer);                                 // ordered since
        await SeedOrderAsync(productId, Now.AddHours(-20), OrderStatus.Accepted, "bought@test.com", buyer);
        await SeedCartAsync(productId, Now.AddDays(-4), guestEmail: "old@test.com");              // older than delay + 36 h
        await SeedCartAsync(productId, Now.AddHours(-30), guestEmail: "quiet@test.com", optIn: false);
        await SeedCartAsync(productId, Now.AddHours(-2), guestEmail: "fresh@test.com");           // not idle long enough

        await using (var db = NewContext())
        {
            db.MarketingSuppressions.Add(new MarketingSuppression { RecipientEmail = "Gone@Test.com", SuppressedOnUtc = Now, Source = "test" });
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart"));
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
            Assert.Equal(0, (await RunAsync(db)).Sent);
        Assert.Empty(_templates.Sent);
    }

    [Fact]
    public async Task A_second_abandoned_rule_counts_from_the_shoppers_last_activity_not_the_first_email()
    {
        // Real time: the database stamps a cart edit with the wall clock, which is what moved the shopper's last activity.
        var now = DateTime.UtcNow;
        var productId = SeedProduct();
        var customerId = await SeedCustomerAsync("twice@test.com");
        await SeedCartAsync(productId, now.AddHours(-30), customerId);

        await using (var db = NewContext())
        {
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart"));
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 2, "followup.abandoned-cart"));
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
            Assert.Equal(1, (await RunAsync(db, now)).Sent);              // the 1-day reminder
        await using (var db = NewContext())
            Assert.Equal(1, (await RunAsync(db, now.AddHours(20))).Sent); // 50 h idle: the 2-day reminder
        Assert.Equal(2, _templates.Sent.Count);
    }

    [Fact]
    public async Task A_switched_off_template_sends_nothing_and_mints_no_coupon()
    {
        var productId = SeedProduct();
        var customerId = await SeedCustomerAsync("off@test.com");
        await SeedCartAsync(productId, Now.AddHours(-30), customerId);
        var other = await SeedCustomerAsync("on@test.com");
        await SeedCartAsync(productId, Now.AddHours(-29), other);
        _templates.Disabled.Add("followup.off");

        await using (var db = NewContext())
        {
            var discount = new Discount { Name = "Back", RequiresCoupon = true, Value = 10, IsActive = true };
            db.Discounts.Add(discount);
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 1, "followup.off", r => r.DiscountId = discount.Id));
            await db.SaveChangesAsync();
        }
        await using (var db = NewContext())
        {
            // A working rule runs after it and saves; the switched-off rule's codes must not ride along.
            db.FollowupRules.Add(Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart"));
            await db.SaveChangesAsync();
            await db.FollowupRules.Where(r => r.TemplateKey == "followup.abandoned-cart")
                .ExecuteUpdateAsync(u => u.SetProperty(r => r.CreatedOnUtc, DateTime.UtcNow.AddDays(1)));
        }
        await using (var db = NewContext())
            Assert.Equal(2, (await RunAsync(db)).Sent);

        await using (var db = NewContext())
        {
            Assert.Equal(0, await db.CouponCodes.CountAsync());
            Assert.Equal(2, await db.FollowupLogs.CountAsync());
            Assert.Equal(2, _templates.Sent.Count(s => s.Key == "followup.abandoned-cart"));
        }
    }

    [Fact]
    public async Task Order_followup_respects_window_dates_and_order_cancels()
    {
        var productId = SeedProduct();
        await SeedOrderAsync(productId, Now.AddDays(-3), OrderStatus.Accepted, "due@test.com");
        await SeedOrderAsync(productId, Now.AddDays(-1), OrderStatus.Accepted, "early@test.com");     // delay not reached
        await SeedOrderAsync(productId, Now.AddDays(-30), OrderStatus.Accepted, "stale@test.com");    // past the 14-day window
        await SeedOrderAsync(productId, Now.AddDays(-3), OrderStatus.Accepted, "again@test.com");
        await SeedOrderAsync(productId, Now.AddDays(-1), OrderStatus.Accepted, "again@test.com");     // newer order cancels

        await using (var db = NewContext())
        {
            db.FollowupRules.Add(Rule(FollowupRuleType.OrderFollowup, 2, "followup.order", r => r.CancelOnNewerOrder = true));
            db.FollowupRules.Add(Rule(FollowupRuleType.OrderFollowup, 2, "followup.order", r => r.EndDateUtc = Now.AddDays(-1))); // ended
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
            Assert.Equal(1, (await RunAsync(db)).Sent);
        Assert.Equal("due@test.com", Assert.Single(_templates.Sent).To);
    }

    [Fact]
    public async Task Review_email_links_to_a_page_where_a_guest_reviews_each_item_once()
    {
        var productId = SeedProduct(p => p.Name = "Bipod");
        var orderId = await SeedOrderAsync(productId, Now.AddDays(-9), OrderStatus.Shipped, "sam@test.com");
        await SeedOrderAsync(productId, Now.AddDays(-9), OrderStatus.Accepted, "notyet@test.com"); // not shipped

        await using (var db = NewContext())
        {
            db.FollowupRules.Add(Rule(FollowupRuleType.Review, 8, "followup.review"));
            await db.SaveChangesAsync();
        }
        await using (var db = NewContext())
            Assert.Equal(1, (await RunAsync(db)).Sent);

        var sent = Assert.Single(_templates.Sent);
        Assert.Equal("sam@test.com", sent.To);
        var token = Uri.UnescapeDataString(sent.Vars["reviewUrl"].Split("token=")[1]);

        await using (var db = NewContext())
        {
            var page = await new GetFollowupReviewOrderQueryHandler(db, _tokens).Handle(new GetFollowupReviewOrderQuery(token), default);
            var item = Assert.Single(page.Items);
            Assert.Equal("Bipod", item.Name);
            Assert.False(item.AlreadyReviewed);
        }

        var settings = new InMemorySettingsService();
        SubmitFollowupReviewsCommandHandler Submit(AppDbContext db)
            => new(db, _tokens, settings, new FakeEmailEnqueuer(), new FixedClock(Now), new NoSpam());
        var command = new SubmitFollowupReviewsCommand(token, "Sam G.", new List<FollowupReviewInput> { new(productId, 5, "Solid", "Works great") });

        await using (var db = NewContext())
            Assert.Equal(1, await Submit(db).Handle(command, default));
        await using (var db = NewContext())
            Assert.Equal(0, await Submit(db).Handle(command, default)); // already reviewed from this order

        await using (var db = NewContext())
        {
            var review = await db.ProductReviews.SingleAsync(r => r.ProductId == productId);
            Assert.Null(review.CustomerId);
            Assert.Equal(orderId, review.OrderId);
            Assert.Equal("Sam G.", review.ReviewerName);
            Assert.Equal(ReviewStatus.Pending, review.Status);
            await Assert.ThrowsAsync<NotFoundException>(() =>
                new GetFollowupReviewOrderQueryHandler(db, _tokens).Handle(new GetFollowupReviewOrderQuery("bogus"), default));
        }
    }

    [Fact]
    public async Task Cart_link_marks_the_rule_and_hands_back_the_guest_session()
    {
        var productId = SeedProduct();
        var cartId = await SeedCartAsync(productId, Now.AddHours(-30), guestEmail: "back@test.com");
        Guid ruleId;
        await using (var db = NewContext())
        {
            var rule = Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart");
            db.FollowupRules.Add(rule);
            await db.SaveChangesAsync();
            ruleId = rule.Id;
        }

        var token = _tokens.Generate(FollowupEmailComposer.CartLinkKind, cartId, ruleId, TimeSpan.FromDays(1));
        await using (var db = NewContext())
        {
            var result = await new RestoreFollowupCartCommandHandler(db, _tokens).Handle(new RestoreFollowupCartCommand(token), default);
            Assert.True(result.Restored);
            Assert.False(result.RequiresLogin);
            Assert.Equal((await db.Carts.AsNoTracking().SingleAsync(c => c.Id == cartId)).SessionId, result.SessionId);
            Assert.Equal(ruleId, (await db.Carts.AsNoTracking().SingleAsync(c => c.Id == cartId)).FollowupRuleId);

            var review = _tokens.Generate(FollowupEmailComposer.ReviewLinkKind, cartId, ruleId, TimeSpan.FromDays(1));
            Assert.False((await new RestoreFollowupCartCommandHandler(db, _tokens).Handle(new RestoreFollowupCartCommand(review), default)).Restored);
        }
    }

    [Fact]
    public async Task Deleting_a_rule_keeps_orders_but_drops_the_link()
    {
        var productId = SeedProduct();
        Guid ruleId, orderId = await SeedOrderAsync(productId, Now.AddDays(-1), OrderStatus.Accepted, "x@test.com");
        await using (var db = NewContext())
        {
            var rule = Rule(FollowupRuleType.AbandonedCart, 1, "followup.abandoned-cart");
            db.FollowupRules.Add(rule);
            await db.SaveChangesAsync();
            ruleId = rule.Id;
            await db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(u => u.SetProperty(o => o.FollowupRuleId, ruleId));
        }

        await using (var db = NewContext())
        {
            var dto = (await new ListFollowupRulesQueryHandler(db).Handle(new ListFollowupRulesQuery(), default)).Single(r => r.Id == ruleId);
            Assert.Equal(1, dto.Conversions);
            await new DeleteFollowupRuleCommandHandler(db).Handle(new DeleteFollowupRuleCommand(ruleId), default);
        }
        await using (var db = NewContext())
        {
            Assert.False(await db.FollowupRules.AnyAsync(r => r.Id == ruleId));
            Assert.Null((await db.Orders.SingleAsync(o => o.Id == orderId)).FollowupRuleId);
        }
    }

    private sealed class NoSpam : ISpamFilter
    {
        public Task EnsureNotSpamAsync(SpamCheckRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> VerifyKeyAsync(string apiKey, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class RecordingTemplates : IEmailTemplateSender
    {
        public sealed record Send(string Key, string To, IReadOnlyDictionary<string, string> Vars, EmailTemplateSendOptions? Options);
        public List<Send> Sent { get; } = new();
        public HashSet<string> Disabled { get; } = new();

        public Task<bool> SendAsync(string templateKey, string recipientEmail, string? recipientName,
            IReadOnlyDictionary<string, string> variables, CancellationToken cancellationToken = default)
            => SendAsync(templateKey, recipientEmail, recipientName, variables, null, cancellationToken);

        public Task<bool> SendAsync(string templateKey, string recipientEmail, string? recipientName,
            IReadOnlyDictionary<string, string> variables, EmailTemplateSendOptions? options, CancellationToken cancellationToken = default)
        {
            if (Disabled.Contains(templateKey)) return Task.FromResult(false);
            Sent.Add(new Send(templateKey, recipientEmail, variables, options));
            return Task.FromResult(true);
        }
    }
}
