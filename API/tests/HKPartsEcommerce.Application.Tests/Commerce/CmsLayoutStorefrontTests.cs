using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsWidgets;
using HKPartsEcommerce.Application.Features.Overlays;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>
/// Layout content on the storefront (PHP parity): widget placements carry their page location, Media
/// Center entries resolve by slug only while live, and overlays accept the PHP template names.
/// </summary>
public class CmsLayoutStorefrontTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    private async Task<Guid> PageAsync(string slug)
    {
        using var db = NewContext();
        var page = new CMSPage { Title = slug, Slug = slug, Status = CmsContentStatus.Published };
        db.CMSPages.Add(page);
        await db.SaveChangesAsync();
        return page.Id;
    }

    [Fact]
    public async Task Widget_page_placement_keeps_its_location_and_defaults_to_after_content()
    {
        var home = await PageAsync("home-page");
        var shipping = await PageAsync("shipping-returns");

        CmsWidgetDto saved;
        using (var db = NewContext())
        {
            saved = await new SaveCmsWidgetCommandHandler(db).Handle(new SaveCmsWidgetCommand(null, "Why Choose Us",
                Template: "features-section",
                Pages: new List<CmsWidgetPageInput>
                {
                    new() { PageId = home, Location = CmsWidgetLocations.UpperBody },
                    new() { PageId = shipping },
                }), CancellationToken.None);
        }

        Assert.Equal(CmsWidgetLocations.UpperBody, saved.Pages.Single(p => p.PageId == home).Location);
        Assert.Equal(CmsWidgetLocations.AfterContent, saved.Pages.Single(p => p.PageId == shipping).Location);

        var validator = new SaveCmsWidgetCommandValidator();
        var bad = validator.Validate(new SaveCmsWidgetCommand(null, "W", Pages: new List<CmsWidgetPageInput> { new() { PageId = home, Location = "sidebar" } }));
        Assert.False(bad.IsValid);
    }

    [Fact]
    public async Task Media_detail_carries_the_content_of_its_component_relations()
    {
        using (var db = NewContext())
        {
            var media = new CMSComponent { Name = "Media", Alias = "media", IsActive = true };
            var features = new CMSComponent { Name = "Features", Alias = "features", IsActive = true };
            var secret = new CMSComponent
            {
                Name = "Members", Alias = "members", IsActive = true,
                SecurityLevel = CmsComponentSecurity.AllEntries, SecurityCheckName = "access",
            };
            CMSComponentEntry Of(CMSComponent c, string name, DateTime? expires = null) =>
                new() { Component = c, Name = name, Summary = $"<p>{name}</p>", IsActive = true, ExpireAtUtc = expires };
            var entry = new CMSComponentEntry { Component = media, Name = "Pistols", Slug = "pistols", IsActive = true, Url = "https://youtu.be/x" };
            var linked = new[]
            {
                Of(features, "Shipping"), Of(secret, "Hidden"), Of(features, "Expired", Now.AddDays(-1)), Of(features, "Checkout"),
            };
            for (var i = 0; i < linked.Length; i++)
                entry.Relations.Add(new CMSComponentEntryRelation { RelatedEntry = linked[i], DisplayOrder = i });
            db.CMSComponentEntries.Add(entry);
            await db.SaveChangesAsync();
        }

        using (var db = NewContext())
        {
            var dto = await new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntryQuery("media", "pistols"), CancellationToken.None);

            // Saved order; expired and access-restricted entries are left out.
            Assert.Equal(new[] { "Shipping", "Checkout" }, dto.Related.Select(r => r.Name));
            Assert.All(dto.Related, r => Assert.Equal("Features", r.ComponentName));
            Assert.Equal(new[] { "<p>Shipping</p>", "<p>Checkout</p>" }, dto.Related.Select(r => r.Entry!.Summary));
        }
    }

    [Fact]
    public async Task Media_is_listed_by_its_linked_product_and_catalog_category()
    {
        var linked = SeedProduct(p => p.IsPublished = true);
        var other = SeedProduct(p => p.IsPublished = true);
        var category = SeedCategory("Pistols");
        var otherCategory = SeedCategory("Rifles");
        using (var db = NewContext())
        {
            var media = new CMSComponent { Name = "Media", Alias = "media", IsActive = true };
            var entry = new CMSComponentEntry { Component = media, Name = "Linked", Slug = "linked", IsActive = true };
            entry.Products.Add(new CMSComponentEntryProduct { ProductId = linked });
            entry.ProductCategories.Add(new CMSComponentEntryCategory { CategoryId = category });
            db.CMSComponentEntries.AddRange(entry, new CMSComponentEntry { Component = media, Name = "Unlinked", Slug = "unlinked", IsActive = true });
            await db.SaveChangesAsync();
        }

        async Task<string[]> NamesAsync(Guid? product = null, Guid? cat = null)
        {
            using var db = NewContext();
            var rows = await new GetPublicCmsComponentEntriesQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntriesQuery("media", ProductCategoryId: cat, ProductId: product), CancellationToken.None);
            return rows.Select(r => r.Name).ToArray();
        }

        Assert.Equal(new[] { "Linked" }, await NamesAsync(product: linked));
        Assert.Empty(await NamesAsync(product: other));
        Assert.Equal(new[] { "Linked" }, await NamesAsync(cat: category));
        Assert.Empty(await NamesAsync(cat: otherCategory));
    }

    [Fact]
    public async Task Media_entry_by_slug_is_found_only_while_live()
    {
        using (var db = NewContext())
        {
            var media = new CMSComponent { Name = "Media", Alias = "media", IsActive = true };
            var blog = new CMSComponentCategory { Component = media, Name = "Blog", Slug = "blog", IsActive = true };
            var hidden = new CMSComponentCategory { Component = media, Name = "Hidden", Slug = "hidden", IsActive = false };
            db.CMSComponents.Add(media);
            db.CMSComponentCategories.AddRange(blog, hidden);
            db.CMSComponentEntries.AddRange(
                new CMSComponentEntry { Component = media, Category = blog, Name = "VP9 Update", Slug = "vp9-update", IsActive = true },
                new CMSComponentEntry { Component = media, Name = "Old", Slug = "old-news", IsActive = true, ExpireAtUtc = Now.AddDays(-1) },
                new CMSComponentEntry { Component = media, Name = "Draft", Slug = "draft", IsActive = false });
            await db.SaveChangesAsync();
        }

        using (var db = NewContext())
        {
            var handler = new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies());
            var entry = await handler.Handle(new GetPublicCmsComponentEntryQuery("media", "vp9-update"), CancellationToken.None);
            Assert.Equal("VP9 Update", entry.Name);
            Assert.Equal("blog", entry.CategorySlug);

            await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetPublicCmsComponentEntryQuery("media", "old-news"), CancellationToken.None));
            await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetPublicCmsComponentEntryQuery("media", "draft"), CancellationToken.None));
            await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetPublicCmsComponentEntryQuery("features", "vp9-update"), CancellationToken.None));

            var categories = await new GetPublicCmsComponentCategoriesQueryHandler(db)
                .Handle(new GetPublicCmsComponentCategoriesQuery("media"), CancellationToken.None);
            Assert.Equal(new[] { "blog" }, categories.Select(c => c.Slug));
        }
    }

    [Theory]
    [InlineData("newsletter-corner", true)]
    [InlineData("banner", true)]
    [InlineData("promotional-exit-survey", true)]
    [InlineData("custom", true)]
    [InlineData("newsletter", true)] // rows saved before templates were split by campaign type
    [InlineData("popup", false)]
    public void Overlay_accepts_php_template_names(string template, bool valid)
    {
        var result = new SaveOverlayCommandValidator().Validate(new SaveOverlayCommand(null, Guid.NewGuid(), "Overlay", Template: template));
        Assert.Equal(valid, result.Errors.All(e => e.PropertyName != nameof(SaveOverlayCommand.Template)));
    }

    [Fact]
    public void Php_delay_types_are_all_accepted()
    {
        foreach (var delay in new[] { "none", "seconds", "pages", "both", "trigger", "trigger_hover", "scroll", "inactivity", "sequence", "sequence_delay", "exit" })
            Assert.Contains(delay, OverlayOptions.DelayTypes);
    }
}
