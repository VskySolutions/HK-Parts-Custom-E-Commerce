using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.CmsPages;
using HKPartsEcommerce.Application.Features.Seo;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>PHP Pages parity, 2026-12-09: per-page widget content (body / images / category) and the SEO "Generate" button.</summary>
public class CmsPageWidgetContentAndAiMetaTests : CatalogTestBase
{
    private sealed class FakeAi : IAiMetaGenerator
    {
        public string? LastContent { get; private set; }
        public Task<AiMetaResult> GenerateAsync(string content, CancellationToken cancellationToken = default)
        {
            LastContent = content;
            return Task.FromResult(new AiMetaResult("A title", "A description"));
        }
    }

    [Fact]
    public async Task Generate_meta_needs_150_characters_of_text()
    {
        var ai = new FakeAi();
        var handler = new GenerateSeoMetaCommandHandler(ai);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new GenerateSeoMetaCommand("About us", "<p>Short</p>", "<p>Too short.</p>"), default));
        Assert.Null(ai.LastContent);
    }

    [Fact]
    public async Task Generate_meta_sends_plain_text_name_body_summary_capped_at_1000()
    {
        var ai = new FakeAi();
        var body = "<h2>Our&nbsp;story</h2><script>alert(1)</script><p>" + new string('x', 2000) + "</p>";

        var result = await new GenerateSeoMetaCommandHandler(ai)
            .Handle(new GenerateSeoMetaCommand("About us", "<b>Summary</b>", body), default);

        Assert.Equal("A title", result.Title);
        Assert.NotNull(ai.LastContent);
        Assert.StartsWith("About us Our story x", ai.LastContent);
        Assert.DoesNotContain("<", ai.LastContent);
        Assert.DoesNotContain("alert", ai.LastContent);
        Assert.Equal(GenerateSeoMetaCommandHandler.MaxContentLength, ai.LastContent!.Length);
    }

    private async Task<(Guid PageId, Guid PlacementId, Guid CategoryId, Guid OtherCategoryId, Guid MediaId)> SeedAsync()
    {
        using var db = NewContext();
        var page = new CMSPage { Title = "Widgets page", Slug = "widgets-" + Guid.NewGuid().ToString("n")[..8], Status = CmsContentStatus.Published };
        var component = new CMSComponent { Name = "Testimonials", Alias = "t-" + Guid.NewGuid().ToString("n")[..8] };
        var other = new CMSComponent { Name = "Features", Alias = "f-" + Guid.NewGuid().ToString("n")[..8] };
        db.CMSPages.Add(page);
        db.CMSComponents.AddRange(component, other);
        await db.SaveChangesAsync();

        var cat = new CMSComponentCategory { ComponentId = component.Id, Name = "Customers" };
        var otherCat = new CMSComponentCategory { ComponentId = other.Id, Name = "Elsewhere" };
        var widget = new CMSWidget { Name = "Kind words", ComponentId = component.Id };
        var media = new Media { OriginalFileName = "a.jpg", SeoFileName = "a.jpg", AssetKey = "media/a.jpg", MimeType = "image/jpeg", Url = "/uploads/media/a.jpg" };
        db.CMSComponentCategories.AddRange(cat, otherCat);
        db.CMSWidgets.Add(widget);
        db.Media.Add(media);
        await db.SaveChangesAsync();

        var placement = new CMSWidgetPage { PageId = page.Id, WidgetId = widget.Id };
        db.CMSWidgetPages.Add(placement);
        await db.SaveChangesAsync();
        return (page.Id, placement.Id, cat.Id, otherCat.Id, media.Id);
    }

    [Fact]
    public async Task Page_widget_saves_body_images_and_a_category_of_its_component()
    {
        var s = await SeedAsync();

        List<CmsPageWidgetDto> list;
        using (var db = NewContext())
            list = await new UpdateCmsPageWidgetCommandHandler(db).Handle(new UpdateCmsPageWidgetCommand(
                s.PageId, s.PlacementId, "after_content", "Heading", "<p>Sum</p>", "cls",
                Body: "<p>Body</p>", ImageMediaId: s.MediaId, ImageAlt: " Alt ", Image2MediaId: null, Image2Alt: null,
                CategoryId: s.CategoryId), default);

        var w = Assert.Single(list);
        Assert.Equal("<p>Body</p>", w.Body);
        Assert.Equal(s.MediaId, w.ImageMediaId);
        Assert.Equal("/uploads/media/a.jpg", w.ImageUrl);
        Assert.Equal("Alt", w.ImageAlt);
        Assert.Equal(s.CategoryId, w.CategoryId);
        Assert.NotNull(w.ComponentId);
    }

    [Fact]
    public async Task Page_widget_rejects_a_category_of_another_component()
    {
        var s = await SeedAsync();

        using var db = NewContext();
        await Assert.ThrowsAsync<ValidationException>(() => new UpdateCmsPageWidgetCommandHandler(db).Handle(
            new UpdateCmsPageWidgetCommand(s.PageId, s.PlacementId, CategoryId: s.OtherCategoryId), default));
    }
}
