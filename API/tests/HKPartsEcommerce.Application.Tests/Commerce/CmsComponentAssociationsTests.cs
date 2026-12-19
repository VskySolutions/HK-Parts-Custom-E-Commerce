using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>
/// Manage Components → Associations (PHP sort_by_category, category-sort, entry-category-sort, category-related).
/// </summary>
public class CmsComponentAssociationsTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    private static CMSComponent Component(string alias, int sortByCategory, params string[] fields) => new()
    {
        Name = alias, Alias = alias, IsActive = true, SortByCategory = sortByCategory,
        FieldsJson = CmsComponentFields.Serialize(fields.Select(f => new CmsComponentFieldDto { Key = f, Enabled = true })),
    };

    [Fact]
    public async Task Sort_entries_by_category_orders_the_category_page()
    {
        Guid compId, catId, a, b, c;
        using (var db = NewContext())
        {
            var comp = Component("media", CmsCategorySort.EntriesByCategory, "category", "slug");
            var cat = new CMSComponentCategory { Component = comp, Name = "Blog", Slug = "blog", IsActive = true };
            db.CMSComponents.Add(comp);
            db.CMSComponentCategories.Add(cat);
            await db.SaveChangesAsync();
            (compId, catId) = (comp.Id, cat.Id);
        }

        async Task<Guid> Add(string name)
        {
            using var db = NewContext();
            var dto = await new SaveCmsComponentEntryCommandHandler(db).Handle(
                new SaveCmsComponentEntryCommand(null, compId, name, Slug: name.ToLowerInvariant(), CategoryIds: new List<Guid> { catId }), CancellationToken.None);
            return dto.Id;
        }
        a = await Add("A");
        b = await Add("B");
        c = await Add("C");

        using (var db = NewContext())
            await new ReorderCmsComponentEntriesCommandHandler(db).Handle(new ReorderCmsComponentEntriesCommand(compId, new() { c, a, b }, CategoryId: catId), CancellationToken.None);

        using (var db = NewContext())
        {
            var admin = await new ListCmsComponentEntriesQueryHandler(db).Handle(
                new ListCmsComponentEntriesQuery(compId, PageSize: 0, CategoryId: catId, CategoryOrder: true), CancellationToken.None);
            Assert.Equal(new[] { "C", "A", "B" }, admin.Items.Select(x => x.Name));

            var site = await new GetPublicCmsComponentEntriesQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntriesQuery("media", CategorySlug: "blog"), CancellationToken.None);
            Assert.Equal(new[] { "C", "A", "B" }, site.Select(x => x.Name));

            // Without a category the component's own list order is unchanged.
            var all = await new GetPublicCmsComponentEntriesQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntriesQuery("media"), CancellationToken.None);
            Assert.Equal(new[] { "A", "B", "C" }, all.Select(x => x.Name));
        }
    }

    [Fact]
    public async Task Sort_categories_by_entry_keeps_the_chosen_order()
    {
        Guid compId, x, y, z;
        using (var db = NewContext())
        {
            var comp = Component("guides", CmsCategorySort.CategoriesByEntry, "category");
            db.CMSComponents.Add(comp);
            var cats = new[] { "X", "Y", "Z" }.Select((n, i) => new CMSComponentCategory { Component = comp, Name = n, Slug = n.ToLowerInvariant(), DisplayOrder = i, IsActive = true }).ToList();
            db.CMSComponentCategories.AddRange(cats);
            await db.SaveChangesAsync();
            (compId, x, y, z) = (comp.Id, cats[0].Id, cats[1].Id, cats[2].Id);
        }

        using (var db = NewContext())
        {
            var dto = await new SaveCmsComponentEntryCommandHandler(db).Handle(
                new SaveCmsComponentEntryCommand(null, compId, "Entry", CategoryIds: new List<Guid> { z, x, y }), CancellationToken.None);
            Assert.Equal(new[] { "Z", "X", "Y" }, dto.Categories.Select(c => c.Name));
            Assert.Equal(z, dto.CategoryId);
        }
    }

    [Fact]
    public async Task Category_relations_save_pages_categories_and_entries()
    {
        Guid compId, otherId, catId, cat2Id, pageId, ownEntry, otherEntry;
        using (var db = NewContext())
        {
            var other = Component("features", CmsCategorySort.None);
            var comp = Component("media", CmsCategorySort.None, "category", "ctgPages", "ctgCategory");
            db.CMSComponents.AddRange(comp, other);
            await db.SaveChangesAsync();
            comp.CategoryRelatedComponentsJson = $"[\"{comp.Id}\",\"{other.Id}\"]";
            var cat = new CMSComponentCategory { Component = comp, Name = "Blog", Slug = "blog", IsActive = true };
            var cat2 = new CMSComponentCategory { Component = comp, Name = "News", Slug = "news", IsActive = true };
            var page = new CMSPage { Title = "About", Slug = "about-us" };
            var own = new CMSComponentEntry { Component = comp, Name = "Post", IsActive = true };
            var feat = new CMSComponentEntry { Component = other, Name = "Fast shipping", IsActive = true };
            db.AddRange(cat, cat2, page, own, feat);
            await db.SaveChangesAsync();
            (compId, otherId, catId, cat2Id, pageId, ownEntry, otherEntry) = (comp.Id, other.Id, cat.Id, cat2.Id, page.Id, own.Id, feat.Id);
        }

        using (var db = NewContext())
        {
            var saved = await new SaveCmsCategoryRelationsCommandHandler(db).Handle(new SaveCmsCategoryRelationsCommand(compId, catId,
                PageIds: new() { pageId }, CategoryIds: new() { cat2Id, catId },
                Components: new() { new(compId, new() { ownEntry }), new(otherId, new() { otherEntry }) }), CancellationToken.None);

            Assert.True(saved.PagesEnabled);
            Assert.True(saved.CategoriesEnabled);
            Assert.Equal(new[] { pageId }, saved.PageIds);
            Assert.Equal(new[] { cat2Id }, saved.CategoryIds); // a category is never related to itself
            Assert.Equal(new[] { ownEntry }, saved.Components.Single(c => c.IsSelf).EntryIds);
            Assert.Equal(new[] { otherEntry }, saved.Components.Single(c => !c.IsSelf).EntryIds);
        }

        using (var db = NewContext())
        {
            // The component's own entry is now in the category, as if ticked on the entry; it became its main category.
            var entry = await db.CMSComponentEntries.Include(e => e.ComponentCategories).SingleAsync(e => e.Id == ownEntry);
            Assert.Equal(catId, entry.CategoryId);
            Assert.Single(entry.ComponentCategories);

            await new SaveCmsCategoryRelationsCommandHandler(db).Handle(new SaveCmsCategoryRelationsCommand(compId, catId,
                Components: new() { new(compId, new()) }), CancellationToken.None);
        }

        using (var db = NewContext())
        {
            var entry = await db.CMSComponentEntries.Include(e => e.ComponentCategories).SingleAsync(e => e.Id == ownEntry);
            Assert.Null(entry.CategoryId);
            Assert.Empty(entry.ComponentCategories);
            // The other component's ticks were left alone (not in that request).
            Assert.Equal(3, await db.CMSComponentCategoryRelations.CountAsync(r => r.CategoryId == catId));

            await new DeleteCmsComponentCategoryCommandHandler(db).Handle(new DeleteCmsComponentCategoryCommand(cat2Id), CancellationToken.None);
            Assert.Equal(2, await db.CMSComponentCategoryRelations.CountAsync(r => r.CategoryId == catId));
        }
    }
}
