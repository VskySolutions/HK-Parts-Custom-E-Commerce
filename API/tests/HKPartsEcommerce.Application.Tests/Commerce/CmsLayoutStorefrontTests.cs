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
