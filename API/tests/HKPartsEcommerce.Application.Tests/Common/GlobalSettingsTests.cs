using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.SystemSettings;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Persistence;
using HKPartsEcommerce.Infrastructure.Settings;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Common;

/// <summary>Global Settings (PHP settings_global): scope, Restricted, linked social/robots, storefront config, order tracking.</summary>
public class GlobalSettingsTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly InMemorySettingsService _platform = new();

    private static readonly FakeCurrentUser Admin = new() { UserId = Guid.NewGuid(), Email = "admin@test", Roles = new[] { "TenantAdmin" } };
    private static readonly FakeCurrentUser Super = new() { UserId = Guid.NewGuid(), Email = "dev@test", Roles = new[] { "SuperAdmin" } };

    /// <summary>Makes sure the built-in definitions exist (the test DB is not seeded) with blank values.</summary>
    private static async Task SeedAsync(AppDbContext db)
    {
        var have = await db.SystemSettings.Where(s => s.StoreId == null).Select(s => s.Code).ToListAsync();
        db.SystemSettings.AddRange(GlobalSettingCatalog.Build().Where(s => !have.Contains(s.Code)));
        await db.SaveChangesAsync();
        await db.SystemSettings.Where(s => s.Scope == SystemSettingScopes.Global)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.Value, (string?)null));
    }

    private SaveSystemSettingValuesCommandHandler Save(AppDbContext db, FakeCurrentUser user)
        => new(db, new SystemSettingsService(db, _cache), user, new FixedClock(Now), _platform);

    private Task<IReadOnlyList<SystemSettingDto>> SaveGlobal(AppDbContext db, FakeCurrentUser user, Dictionary<string, string?> values)
        => Save(db, user).Handle(new SaveSystemSettingValuesCommand(null, values, SystemSettingScopes.Global), default);

    [Fact]
    public async Task Global_and_system_pages_list_only_their_own_rows()
    {
        await using var db = NewContext();
        await SeedAsync(db);

        var global = await new GetSystemSettingsQueryHandler(db, Admin, _platform).Handle(new GetSystemSettingsQuery(null, SystemSettingScopes.Global), default);
        var system = await new GetSystemSettingsQueryHandler(db, Admin, _platform).Handle(new GetSystemSettingsQuery(null), default);

        Assert.All(global, s => Assert.Equal(SystemSettingScopes.Global, s.Scope));
        Assert.Contains(global, s => s.Code == GlobalSettingCodes.GaId);
        Assert.DoesNotContain(system, s => s.Code == GlobalSettingCodes.GaId);

        // Restricted scripts: read-only for a TenantAdmin, editable for a SuperAdmin.
        Assert.True(global.Single(s => s.Code == GlobalSettingCodes.ScriptsHead).ReadOnly);
        var asSuper = await new GetSystemSettingsQueryHandler(db, Super, _platform).Handle(new GetSystemSettingsQuery(null, SystemSettingScopes.Global), default);
        Assert.False(asSuper.Single(s => s.Code == GlobalSettingCodes.ScriptsHead).ReadOnly);
    }

    [Fact]
    public async Task Restricted_value_needs_a_super_admin_and_contact_list_loses_spaces()
    {
        await using var db = NewContext();
        await SeedAsync(db);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => SaveGlobal(db, Admin,
            new() { [GlobalSettingCodes.ScriptsHead] = "<script>x()</script>" }));

        var list = await SaveGlobal(db, Super, new()
        {
            [GlobalSettingCodes.ScriptsHead] = "<script>x()</script>",
            [GlobalSettingCodes.ContactToEmail] = "a@test.local, b@test.local",
        });
        Assert.Equal("<script>x()</script>", list.Single(s => s.Code == GlobalSettingCodes.ScriptsHead).Value);
        Assert.Equal("a@test.local,b@test.local", list.Single(s => s.Code == GlobalSettingCodes.ContactToEmail).Value);
        Assert.True(await db.SettingsChangeHistory.AnyAsync(h => h.SettingKey == "global." + GlobalSettingCodes.ScriptsHead));

        // A non-restricted value is fine for a TenantAdmin.
        await SaveGlobal(db, Admin, new() { [GlobalSettingCodes.GaId] = "G-TEST" });
        Assert.Equal("G-TEST", await new SystemSettingsService(db, _cache).GetAsync(GlobalSettingCodes.GaId));
    }

    [Fact]
    public async Task Social_and_robots_save_through_to_branding_and_seo()
    {
        await using var db = NewContext();
        await SeedAsync(db);
        var branding = await db.TenantBrandings.FirstOrDefaultAsync();
        if (branding is null)
        {
            branding = new TenantBranding { BrandName = "Test" };
            db.TenantBrandings.Add(branding);
        }
        branding.SocialLinksJson = "{\"instagram\":\"https://instagram.test/hk\",\"tiktok\":\"https://tiktok.test/hk\"}";
        await db.SaveChangesAsync();

        var list = await new GetSystemSettingsQueryHandler(db, Admin, _platform).Handle(new GetSystemSettingsQuery(null, SystemSettingScopes.Global), default);
        var insta = list.Single(s => s.Code == "socail_instagram");
        Assert.Equal("https://instagram.test/hk", insta.Value);
        Assert.NotNull(insta.LinkedTo);

        await SaveGlobal(db, Admin, new()
        {
            ["social_facebook"] = "https://facebook.test/hk",
            ["socail_instagram"] = "",
            [GlobalSettingCodes.Robots] = "User-agent: *\nDisallow:",
        });

        var json = (await db.TenantBrandings.AsNoTracking().SingleAsync(b => b.Id == branding.Id)).SocialLinksJson!;
        Assert.Contains("\"facebook\":\"https://facebook.test/hk\"", json);
        Assert.DoesNotContain("instagram", json);
        Assert.Contains("tiktok", json); // keys the global page does not know are kept
        Assert.Equal("User-agent: *\nDisallow:", _platform.Values[SeoSettingKeys.RobotsTxt]);
    }

    [Fact]
    public async Task Storefront_config_fills_the_ga_id_into_the_scripts()
    {
        await using var db = NewContext();
        await SeedAsync(db);
        await SaveGlobal(db, Super, new()
        {
            [GlobalSettingCodes.MetaTitleAppend] = "  | HK Parts  ",
            [GlobalSettingCodes.GaEnabled] = "1",
            [GlobalSettingCodes.GaId] = "G-ABC",
            [GlobalSettingCodes.ScriptsHead] = "<script>gtag('config','[google_analytics_id]')</script>",
        });

        var cfg = await new GetPublicGlobalConfigQueryHandler(new SystemSettingsService(db, _cache)).Handle(new GetPublicGlobalConfigQuery(), default);
        Assert.Equal("| HK Parts", cfg.MetaTitleAppend);
        Assert.True(cfg.GaEnabled);
        Assert.False(cfg.GaEcommerceEnabled);
        Assert.Equal("<script>gtag('config','G-ABC')</script>", cfg.HeadScripts);
    }

    [Fact]
    public async Task Order_tracking_fills_variables_safely_and_uses_the_sku_level()
    {
        await using var db = NewContext();
        await SeedAsync(db);
        await SaveGlobal(db, Super, new()
        {
            [GlobalSettingCodes.ScriptsConfirm] = "<script>track('[order_number]','[customer_email]',[grand_total],'[coupon_code]')</script>",
            [GlobalSettingCodes.GaEcommerceEnabled] = "1",
            [GlobalSettingCodes.GaEcommerceSkuLevel] = "master",
        });

        var tax = new TaxCategory { Name = "GS tax" };
        db.TaxCategories.Add(tax);
        await db.SaveChangesAsync();
        var product = new Product { Name = "Trigger", Sku = "MASTER-1", Price = 10m, ProductType = ProductType.Simple, TaxCategoryId = tax.Id };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        Order NewOrder(DateTime placed) => new()
        {
            OrderNumber = "GS" + Guid.NewGuid().ToString("N")[..8],
            PlacedOnUtc = placed,
            CurrencyCode = "USD",
            Subtotal = 20m,
            TaxTotal = 1.5m,
            ShippingTotal = 5m,
            TotalAmount = 26.5m,
            AppliedCouponCode = "SAVE'</script>",
            ShippingAddress = new Address { FirstName = "Buy", LastName = "Er", Email = "buyer@test.local", AddressLine1 = "1 Main", City = "Town", PostalCode = "12345", CountryCode = "US" },
            Lines = { new OrderLineItem { ProductId = product.Id, ProductName = "Trigger - Black", Sku = "SUB-1", Quantity = 2, UnitPrice = 10m, OriginalUnitPrice = 10m, LineTotal = 20m } },
        };
        var recent = NewOrder(Now.AddHours(-1));
        var old = NewOrder(Now.AddDays(-3));
        db.Orders.AddRange(recent, old);
        await db.SaveChangesAsync();

        var handler = new GetOrderConfirmationTrackingQueryHandler(db, new SystemSettingsService(db, _cache), new FixedClock(Now));
        var result = await handler.Handle(new GetOrderConfirmationTrackingQuery(recent.Id), default);

        Assert.Equal($"<script>track('{recent.OrderNumber}','buyer@test.local',26.50,'SAVE/script')</script>", result.Scripts);
        Assert.NotNull(result.Purchase);
        Assert.Equal(26.5m, result.Purchase!.Value);
        Assert.Equal("MASTER-1", Assert.Single(result.Purchase.Items).ItemId);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetOrderConfirmationTrackingQuery(old.Id), default));
    }

    [Fact]
    public async Task Image_upload_width_reads_the_setting()
    {
        await using var db = NewContext();
        await SeedAsync(db);
        var svc = new SystemSettingsService(db, _cache);
        Assert.Equal(0, (await new GetImageUploadSettingsQueryHandler(svc).Handle(new GetImageUploadSettingsQuery(), default)).MaxImageWidth);

        await SaveGlobal(db, Admin, new() { [GlobalSettingCodes.ImageMaxWidth] = "1920" });
        Assert.Equal(1920, (await new GetImageUploadSettingsQueryHandler(svc).Handle(new GetImageUploadSettingsQuery(), default)).MaxImageWidth);
    }
}
