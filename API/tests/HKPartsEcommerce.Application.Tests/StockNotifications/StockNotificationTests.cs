using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.StockNotifications;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.StockNotifications;

/// <summary>"Notify Me" sign-up and the back-in-stock email job.</summary>
public class StockNotificationTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    private readonly FakeEmailTemplateSender _mail = new();

    private (Guid UserId, Guid CustomerId) SeedCustomer()
    {
        using var db = NewContext();
        var email = $"c-{Guid.NewGuid():N}@example.com";
        var user = new User { Email = email, IsActive = true };
        var customer = new Customer { User = user, FirstName = "Ann", LastName = "Lee" };
        db.Customers.Add(customer);
        db.SaveChanges();
        return (user.Id, customer.Id);
    }

    private Guid SeedItem(int stock) => InStock(SeedProduct(p => { p.Name = "Barrel"; p.Slug = "barrel-" + Guid.NewGuid().ToString("N"); p.IsPublished = true; }), stock);

    private void SeedTemplate(bool enabled = true)
    {
        using var db = NewContext();
        db.EmailTemplates.Add(new EmailTemplate { TemplateKey = BackInStockEmails.TemplateKey, Name = "Back In Stock", SubjectLine = "s", HtmlBody = "b", Enabled = enabled });
        db.SaveChanges();
    }

    private void SetStock(Guid productId, int qty)
    {
        using var db = NewContext();
        db.InventoryLevels.Where(l => l.ProductId == productId).ExecuteUpdate(s => s.SetProperty(l => l.StockQuantity, qty));
    }

    private void SeedImported(Guid productId, Guid customerId)
    {
        using var db = NewContext();
        db.StockNotifications.Add(new StockNotification { ProductId = productId, CustomerId = customerId, SignedUpOnUtc = Now.AddYears(-3), Status = StockNotificationStatus.Pending });
        db.SaveChanges();
    }

    private async Task SignUp(Guid? userId, Guid productId, Guid? variantId = null)
    {
        await using var db = NewContext();
        await new RequestStockNotificationCommandHandler(db, new FakeCurrentUser { UserId = userId }, new FixedClock(Now))
            .Handle(new RequestStockNotificationCommand(productId, variantId), default);
    }

    private async Task<(int Sent, bool HeldBack)> Run(bool linksArePublic = true)
    {
        await using var db = NewContext();
        return await BackInStockEmails.RunAsync(db, _mail, new FakeUrlBuilder(), Now, linksArePublic, default);
    }

    [Fact]
    public async Task Customer_is_emailed_once_when_the_item_returns()
    {
        SeedTemplate();
        var (user, _) = SeedCustomer();
        var product = SeedItem(0);
        await SignUp(user, product);
        await SignUp(user, product); // pressing it twice is harmless

        await using (var db = NewContext())
            Assert.Equal(1, await db.StockNotifications.CountAsync(n => n.ProductId == product));
        Assert.Equal(0, (await Run()).Sent);

        SetStock(product, 5);
        Assert.Equal(1, (await Run()).Sent);
        Assert.Equal("Barrel", _mail.LastVariables!["productName"]);
        Assert.StartsWith("https://app.test/shop/product/barrel-", _mail.LastVariables["productUrl"]);
        Assert.Equal(0, (await Run()).Sent);

        await using var check = NewContext();
        var row = await check.StockNotifications.SingleAsync(n => n.ProductId == product);
        Assert.Equal(StockNotificationStatus.Sent, row.Status);
        Assert.Equal(Now, row.SentOnUtc);
    }

    [Fact]
    public async Task Sign_up_needs_a_login_and_an_item_that_is_out_of_stock()
    {
        var (user, _) = SeedCustomer();
        await Assert.ThrowsAsync<UnauthorizedException>(() => SignUp(null, SeedItem(0)));
        await Assert.ThrowsAsync<ConflictException>(() => SignUp(user, SeedItem(3)));
    }

    [Fact]
    public async Task Imported_request_waits_for_a_sell_out_and_duplicates_get_one_email()
    {
        SeedTemplate();
        var (_, customer) = SeedCustomer();
        var product = SeedItem(4);
        SeedImported(product, customer);
        SeedImported(product, customer);

        Assert.Equal(0, (await Run()).Sent); // in stock all along: not a return
        SetStock(product, 0);
        Assert.Equal(0, (await Run()).Sent);
        SetStock(product, 2);
        Assert.Equal(1, (await Run()).Sent);
        Assert.Equal(1, _mail.SentCount);
        Assert.Equal(0, (await Run()).Sent);
    }

    [Fact]
    public async Task Marked_out_of_stock_counts_as_out_until_staff_clear_it()
    {
        SeedTemplate();
        var (user, _) = SeedCustomer();
        var product = SeedItem(5);
        async Task Mark(StockStatus? status)
        {
            await using var db = NewContext();
            await db.Products.Where(p => p.Id == product).ExecuteUpdateAsync(s => s.SetProperty(p => p.StockStatusOverride, status));
        }
        await Mark(StockStatus.OutOfStock);
        await SignUp(user, product);
        Assert.Equal(0, (await Run()).Sent);
        await Mark(null);
        Assert.Equal(1, (await Run()).Sent);
    }

    [Fact]
    public async Task Variant_request_ignores_stock_of_other_variants()
    {
        SeedTemplate();
        var (user, _) = SeedCustomer();
        var product = SeedItem(0);
        var wanted = SeedVariant(product);
        var other = SeedVariant(product);
        void Stock(Guid variant)
        {
            using var db = NewContext();
            var store = new Store { Name = "S" + Guid.NewGuid().ToString("N")[..6], IsEnabled = true };
            db.Stores.Add(store);
            db.InventoryLevels.Add(new InventoryLevel { ProductId = product, ProductVariantId = variant, StoreId = store.Id, StockQuantity = 3 });
            db.SaveChanges();
        }
        await Assert.ThrowsAsync<ConflictException>(() => SignUp(user, product));
        await SignUp(user, product, wanted);
        Stock(other);
        Assert.Equal(0, (await Run()).Sent);
        Stock(wanted);
        Assert.Equal(1, (await Run()).Sent);
    }

    [Fact]
    public async Task Disabled_template_or_localhost_links_keep_the_request_waiting()
    {
        SeedTemplate(enabled: false);
        var (user, _) = SeedCustomer();
        var product = SeedItem(0);
        await SignUp(user, product);
        SetStock(product, 1);
        Assert.Equal((0, false), await Run());

        await using (var db = NewContext())
            await db.EmailTemplates.Where(t => t.TemplateKey == BackInStockEmails.TemplateKey).ExecuteUpdateAsync(s => s.SetProperty(t => t.Enabled, true));
        Assert.Equal((0, true), await Run(linksArePublic: false));
        Assert.Equal(1, (await Run()).Sent);
    }
}
