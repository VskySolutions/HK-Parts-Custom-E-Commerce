using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Features.Stores;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Stores;

/// <summary>
/// Store Information email tokens (PHP [store_name], [store_hours], [customer_service_number], [support_email]) come
/// from the primary store: the first-created enabled one.
/// </summary>
public class StoreEmailTokensTests : CatalogTestBase
{
    [Fact]
    public async Task Tokens_come_from_the_primary_store_html_encoded()
    {
        using (var db = NewContext())
        {
            db.Stores.Add(new Store
            {
                Name = "Blue Ridge Supplies", DisplayName = "Blue Ridge Supplies | HK & Co", Hours = "Monday - Friday, 9am - 5pm EST",
                ContactPhone = "610-730-6313", ContactEmail = "support@example.com", IsEnabled = true,
                Address = new Address { AddressLine1 = "1 Main St", City = "Reading", StateProvince = "PA", PostalCode = "19601", CountryCode = "US" },
            });
            // A disabled older store and a newer enabled one are not the primary.
            db.Stores.Add(new Store { Name = "Old", IsEnabled = false });
            db.Stores.Add(new Store { Name = "Newer", IsEnabled = true });
            await db.SaveChangesAsync();

            // The audit interceptor stamps CreatedOnUtc on save, so set the dates afterwards.
            await db.Stores.Where(s => s.Name == "Blue Ridge Supplies").ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedOnUtc, new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            await db.Stores.Where(s => s.Name == "Old").ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedOnUtc, new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            await db.Stores.Where(s => s.Name == "Newer").ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedOnUtc, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        }

        using var read = NewContext();
        var t = await StoreEmailTokens.BuildAsync(read, default);

        Assert.Equal("Blue Ridge Supplies | HK &amp; Co", t["storeName"]);
        Assert.Equal("Monday - Friday, 9am - 5pm EST", t["storeHours"]);
        Assert.Equal("610-730-6313", t["customerServiceNumber"]);
        Assert.Equal("support@example.com", t["supportEmail"]);
        Assert.Equal("1 Main St, Reading, PA 19601", t["footerAddress"]);
        Assert.Contains("610-730-6313 (Monday - Friday, 9am - 5pm EST)", t["storeContactBlock"]);
        Assert.Contains("mailto:support@example.com", t["storeContactBlock"]);
    }

    [Fact]
    public async Task Without_a_store_the_tokens_are_empty()
    {
        using var db = NewContext();
        var t = await StoreEmailTokens.BuildAsync(db, default);
        Assert.Equal(string.Empty, t["storeName"]);
        Assert.Equal(string.Empty, t["storeContactBlock"]);
    }
}
