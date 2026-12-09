using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsPages;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>PHP Pages module parity: settings, "Edreamz only" locks, sub-pages, tabs/attributes, drafts, duplicate, widgets.</summary>
public class CmsPagePhpSettingsTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
    private static readonly FakeCurrentUser Editor = new() { UserId = Guid.NewGuid(), Email = "editor@test", Roles = new[] { "TenantAdmin" } };
    private static readonly FakeCurrentUser Super = new() { UserId = Guid.NewGuid(), Email = "dev@test", Roles = new[] { "SuperAdmin" } };

    private sealed class InMemorySettings : ISettingsService
    {
        private readonly Dictionary<string, string?> _values = new();
        public Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
            => Task.FromResult(_values.GetValueOrDefault(key) is string s ? System.Text.Json.JsonSerializer.Deserialize<T>(s) : default);
        public Task SetAsync(string key, string? value, CancellationToken cancellationToken = default)
        {
            _values[key] = value;
            return Task.CompletedTask;
        }
    }

    private static string Slug(string s) => s + "-" + Guid.NewGuid().ToString("n")[..8];

    private async Task<CMSPage> AddPageAsync(string title, Action<CMSPage>? edit = null)
    {
        using var db = NewContext();
        var p = new CMSPage { Title = title, Slug = Slug(title.ToLowerInvariant().Replace(' ', '-')), Status = CmsContentStatus.Published };
        edit?.Invoke(p);
        db.CMSPages.Add(p);
        await db.SaveChangesAsync();
        return p;
    }

    private static UpdateCmsPageCommand UpdateFrom(CMSPage p) => new(p.Id, p.Title, p.Slug, p.Body, p.Status,
        ParentId: p.ParentId, Template: p.Template, Styles: p.Styles, Scripts: p.Scripts);

    [Fact]
    public void Tabs_drop_empty_rows_and_renumber_in_sort_order()
    {
        var json = CmsPageRules.SerializeTabs(new[]
        {
            new CmsPageTabDto { Label = "Second", Body = "<p>2</p>", Sort = 5 },
            new CmsPageTabDto { Label = " ", Body = "", Sort = 1 },
            new CmsPageTabDto { Label = "First", Body = "<p>1</p>", Sort = 2 },
        });
        var tabs = CmsPageRules.ParseTabs(json);

        Assert.Equal(new[] { "First", "Second" }, tabs.Select(t => t.Label));
        Assert.Equal(new[] { 1, 2 }, tabs.Select(t => t.Sort));
        Assert.Null(CmsPageRules.SerializeTabs(Array.Empty<CmsPageTabDto>()));
    }

    [Fact]
    public async Task Edreamz_only_settings_restrict_everyone_but_SuperAdmin()
    {
        var page = await AddPageAsync("Locked URL", p => { p.CanEditUrl = false; p.CanStyle = false; });

        // Editor: the URL, styles and the flags themselves are kept.
        using (var db = NewContext())
        {
            var dto = await new UpdateCmsPageCommandHandler(db, Editor).Handle(
                UpdateFrom(page) with { Slug = "changed-url", Styles = "<style>x{}</style>", CanEditUrl = true, CanDelete = false }, default);
            Assert.Equal(page.Slug, dto.Slug);
            Assert.Null(dto.Styles);
            Assert.False(dto.CanEditUrl);
            Assert.True(dto.CanDelete);
        }

        // SuperAdmin: all of them change.
        var newSlug = Slug("changed-url");
        using (var db = NewContext())
        {
            var dto = await new UpdateCmsPageCommandHandler(db, Super).Handle(
                UpdateFrom(page) with { Slug = newSlug, Styles = "<style>x{}</style>", CanEdit = false }, default);
            Assert.Equal(newSlug, dto.Slug);
            Assert.Equal("<style>x{}</style>", dto.Styles);
            Assert.False(dto.CanEdit);
        }

        // "Can Edit?" off locks the page for the editor.
        using (var db = NewContext())
        {
            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                new UpdateCmsPageCommandHandler(db, Editor).Handle(UpdateFrom(page) with { Slug = newSlug, Title = "Nope" }, default));
        }
    }

    [Fact]
    public async Task Parent_must_allow_subpages_and_not_create_a_cycle()
    {
        var top = await AddPageAsync("Top");
        var child = await AddPageAsync("Child", p => p.ParentId = top.Id);
        var leaf = await AddPageAsync("No subpages", p => p.CanHaveSubpages = false);

        using var db = NewContext();
        var handler = new UpdateCmsPageCommandHandler(db, Super);
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(UpdateFrom(top) with { ParentId = child.Id }, default));
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(UpdateFrom(child) with { ParentId = leaf.Id }, default));
    }

    [Fact]
    public async Task Storefront_respects_the_live_window_and_shows_navigation_tabs_and_attributes()
    {
        var parent = await AddPageAsync("Services");
        var page = await AddPageAsync("Repairs", p =>
        {
            p.ParentId = parent.Id;
            p.Template = "content";
            p.TabsJson = CmsPageRules.SerializeTabs(new[] { new CmsPageTabDto { Label = "Prices", Body = "<p>$</p>", Sort = 1 } });
            p.ExtraJson = CmsExtraFields.SerializeValues(new Dictionary<string, string?> { ["alt1"] = "Open late", ["select1"] = "a" }, CmsExtraFields.PageCatalog);
        });
        await AddPageAsync("Sibling", p => p.ParentId = parent.Id);
        var expired = await AddPageAsync("Old", p => p.ExpireAtUtc = Now.AddDays(-1));
        var future = await AddPageAsync("Soon", p => p.ActiveAtUtc = Now.AddDays(1));

        var settings = new InMemorySettings();
        var clock = new FixedClock(Now);

        // Tabs and attributes are hidden while switched off.
        using (var db = NewContext())
        {
            var dto = await new GetCmsPageBySlugQueryHandler(db, settings, clock).Handle(new GetCmsPageBySlugQuery(page.Slug), default);
            Assert.Empty(dto.Tabs);
            Assert.Empty(dto.ExtraFields);
            Assert.Equal(parent.Slug, dto.Parent?.Slug);
            Assert.Equal(2, dto.SideNavigation.Count);
            Assert.Equal("content", dto.Template);
        }

        await new SaveCmsPageAttributesCommandHandler(settings).Handle(new SaveCmsPageAttributesCommand(true, true, new()
        {
            new CmsExtraFieldDto { Key = "alt1", Enabled = true, Label = "Hours note" },
            new CmsExtraFieldDto { Key = "select1", Enabled = true, Label = "Area", Options = "a, North | b, South" },
        }), default);

        using (var db = NewContext())
        {
            var handler = new GetCmsPageBySlugQueryHandler(db, settings, clock);
            var dto = await handler.Handle(new GetCmsPageBySlugQuery(page.Slug), default);
            Assert.Equal("Prices", Assert.Single(dto.Tabs).Label);
            Assert.Equal(new[] { "Open late", "North" }, dto.ExtraFields.Select(x => x.Display));

            await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetCmsPageBySlugQuery(expired.Slug), default));
            await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetCmsPageBySlugQuery(future.Slug), default));
        }
    }

    [Fact]
    public async Task Publishing_a_draft_replaces_the_content_and_keeps_a_restore_point()
    {
        var page = await AddPageAsync("Draft me", p => p.Body = "<p>live</p>");

        CmsPageDraftDto draft;
        using (var db = NewContext())
        {
            draft = await new SaveCmsPageDraftCommandHandler(db, Editor).Handle(new SaveCmsPageDraftCommand(page.Id, "Spring copy",
                CmsPageDraftTypes.Draft, new CmsPageContent { Title = "Draft me (new)", Body = "<p>draft</p>", ShortDescription = "Short" }), default);
        }
        // Saving a draft doesn't touch the live page.
        using (var db = NewContext())
            Assert.Equal("<p>live</p>", (await db.CMSPages.AsNoTracking().FirstAsync(p => p.Id == page.Id)).Body);

        using (var db = NewContext())
        {
            var dto = await new PublishCmsPageDraftCommandHandler(db, Editor).Handle(new PublishCmsPageDraftCommand(page.Id, draft.Id), default);
            Assert.Equal("<p>draft</p>", dto.Body);
            Assert.Equal("Short", dto.ShortDescription);
            Assert.Equal("Draft me (new)", dto.Title);
            Assert.Equal(page.Slug, dto.Slug);
        }

        using (var db = NewContext())
        {
            var drafts = await new ListCmsPageDraftsQueryHandler(db).Handle(new ListCmsPageDraftsQuery(page.Id), default);
            var restore = Assert.Single(drafts, d => d.DraftType == CmsPageDraftTypes.Restore);
            Assert.Equal("<p>live</p>", restore.Content.Body);
        }
    }

    [Fact]
    public async Task Duplicate_copies_content_and_seo_but_not_the_canonical_url()
    {
        var page = await AddPageAsync("Original", p => { p.Body = "<p>body</p>"; p.Template = "content"; p.CanDelete = false; });
        using (var db = NewContext())
        {
            db.SeoMetadata.Add(new SeoMetadata { EntityType = SeoEntityType.CmsPage, EntityId = page.Id, MetaTitle = "Meta", CanonicalUrl = "https://x/original" });
            await db.SaveChangesAsync();
        }

        CmsPageDto copy;
        using (var db = NewContext())
            copy = await new DuplicateCmsPageCommandHandler(db).Handle(new DuplicateCmsPageCommand(page.Id, "Copy", Slug("copy")), default);

        Assert.Equal("<p>body</p>", copy.Body);
        Assert.Equal("content", copy.Template);
        Assert.Equal(CmsContentStatus.Draft, copy.Status);
        Assert.True(copy.CanDelete);
        using (var db = NewContext())
        {
            var seo = await db.SeoMetadata.AsNoTracking().SingleAsync(s => s.EntityType == SeoEntityType.CmsPage && s.EntityId == copy.Id);
            Assert.Equal("Meta", seo.MetaTitle);
            Assert.Null(seo.CanonicalUrl);
        }
    }

    [Fact]
    public async Task Delete_honours_Can_Delete_and_moves_subpages_up()
    {
        var root = await AddPageAsync("Root");
        var middle = await AddPageAsync("Middle", p => p.ParentId = root.Id);
        var child = await AddPageAsync("Child", p => p.ParentId = middle.Id);
        var locked = await AddPageAsync("Keep", p => p.CanDelete = false);

        using (var db = NewContext())
            await Assert.ThrowsAsync<ConflictException>(() => new DeleteCmsPageCommandHandler(db, Editor).Handle(new DeleteCmsPageCommand(locked.Id), default));

        using (var db = NewContext())
            await new DeleteCmsPageCommandHandler(db, Editor).Handle(new DeleteCmsPageCommand(middle.Id), default);

        using (var db = NewContext())
            Assert.Equal(root.Id, (await db.CMSPages.AsNoTracking().FirstAsync(p => p.Id == child.Id)).ParentId);
    }

    [Fact]
    public async Task Page_widgets_can_be_added_sorted_and_removed()
    {
        var page = await AddPageAsync("With widgets");
        Guid a, b;
        using (var db = NewContext())
        {
            var w1 = new CMSWidget { Name = "Testimonials" };
            var w2 = new CMSWidget { Name = "Features" };
            db.CMSWidgets.AddRange(w1, w2);
            await db.SaveChangesAsync();
            a = w1.Id; b = w2.Id;
        }

        List<CmsPageWidgetDto> list;
        using (var db = NewContext())
        {
            await new AddCmsPageWidgetCommandHandler(db).Handle(new AddCmsPageWidgetCommand(page.Id, a, "upper_body", "Kind words"), default);
            list = await new AddCmsPageWidgetCommandHandler(db).Handle(new AddCmsPageWidgetCommand(page.Id, b), default);
        }
        Assert.Equal(new[] { "Testimonials", "Features" }, list.Select(w => w.WidgetName));
        Assert.Equal("Kind words", list[0].Heading);
        Assert.Equal("after_content", list[1].Location);

        using (var db = NewContext())
            list = await new ReorderCmsPageWidgetsCommandHandler(db).Handle(new ReorderCmsPageWidgetsCommand(page.Id, new() { list[1].Id, list[0].Id }), default);
        Assert.Equal(new[] { "Features", "Testimonials" }, list.Select(w => w.WidgetName));

        using (var db = NewContext())
            list = await new DeleteCmsPageWidgetCommandHandler(db).Handle(new DeleteCmsPageWidgetCommand(page.Id, list[0].Id), default);
        Assert.Equal("Testimonials", Assert.Single(list).WidgetName);
    }
}
