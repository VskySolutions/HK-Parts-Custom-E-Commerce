using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Commerce;

/// <summary>
/// PHP "Manage Components" parity: Settings (parent, has_* switches, hours), Extra Fields, Associations and Security.
/// </summary>
public class CmsComponentPhpSettingsTests : CatalogTestBase
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Extra_field_settings_are_normalised_to_the_catalog()
    {
        var json = CmsExtraFields.Serialize(new[]
        {
            new CmsExtraFieldDto { Key = "select1", Enabled = true, Label = " Size ", SelectType = "checkboxes", Options = "s, Small | m, Medium" },
            new CmsExtraFieldDto { Key = "wysiwyg2", Enabled = true, ShowHeading = true },
            new CmsExtraFieldDto { Key = "nope", Enabled = true },
        }, CmsExtraFields.EntryCatalog);
        var parsed = CmsExtraFields.Parse(json, CmsExtraFields.EntryCatalog);

        Assert.Equal(CmsExtraFields.EntryCatalog.Count, parsed.Count);
        var select = parsed.Single(f => f.Key == "select1");
        Assert.True(select.Enabled);
        Assert.Equal("Size", select.Label);
        Assert.Equal("checkboxes", select.SelectType);
        Assert.Equal(new[] { ("s", "Small"), ("m", "Medium") }, CmsExtraFields.ParseOptions(select.Options));
        Assert.True(parsed.Single(f => f.Key == "wysiwyg2").ShowHeading);
        Assert.DoesNotContain(parsed, f => f.Key == "nope");
        // PHP numbering: alt1-4 and Yes/No 1 are the base entry columns, so the extra slots start at alt5 / yn2.
        Assert.DoesNotContain(parsed, f => f.Key is "alt1" or "yn1");
    }

    [Fact]
    public void Extra_values_keep_only_known_slots()
    {
        var json = CmsExtraFields.SerializeValues(new Dictionary<string, string?>
        {
            ["alt5"] = "  hello ", ["WYSIWYG1"] = "<p>x</p>", ["wysiwyg1Heading"] = "Head", ["yn2"] = "true",
            ["upload1"] = "not-a-guid", ["alt1"] = "base column, not an extra", ["text9"] = "out of range",
        }, CmsExtraFields.EntryCatalog);
        var values = CmsExtraFields.ParseValues(json);

        Assert.Equal("hello", values["alt5"]);
        Assert.Equal("<p>x</p>", values["wysiwyg1"]);
        Assert.Equal("Head", values["wysiwyg1Heading"]);
        Assert.Equal("1", values["yn2"]);
        Assert.False(values.ContainsKey("upload1"));
        Assert.False(values.ContainsKey("alt1"));
        Assert.False(values.ContainsKey("text9"));
    }

    [Fact]
    public void Hours_are_a_full_week_of_HH_mm_times()
    {
        var json = CmsHours.Serialize(new[] { new CmsHoursDto { Day = "Monday", Start = "9:00", End = "17:30:00", LunchStart = "noon" } });
        var week = CmsHours.Parse(json);
        Assert.Equal(7, week.Count);
        var monday = week.Single(d => d.Day == "monday");
        Assert.Equal("09:00", monday.Start);
        Assert.Equal("17:30", monday.End);
        Assert.Null(monday.LunchStart);
        Assert.Null(CmsHours.Serialize(new[] { new CmsHoursDto { Day = "sunday" } }));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("wrong", false)]
    [InlineData("member", true)]
    public void Security_cookie_must_match_the_value(string? cookie, bool passes)
    {
        var c = new CMSComponent { SecurityLevel = CmsComponentSecurity.AllEntries, SecurityType = "cookie", SecurityCheckName = "access", SecurityCheckValue = "member" };
        var cookies = cookie is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["access"] = cookie };
        Assert.Equal(passes, CmsComponentSecurity.Passes(c, cookies));
        // No value configured → the cookie only has to exist (PHP RestrictedFiles).
        c.SecurityCheckValue = null;
        Assert.Equal(cookie is not null, CmsComponentSecurity.Passes(c, cookies));
    }

    [Fact]
    public async Task Storefront_withholds_secured_content_and_shows_enabled_extras()
    {
        Guid mediaId;
        using (var db = NewContext())
        {
            var comp = new CMSComponent
            {
                Name = "Locations", Alias = "locations", IsActive = true,
                FieldsJson = CmsComponentFields.Serialize(new[] { new CmsComponentFieldDto { Key = "address", Enabled = true }, new CmsComponentFieldDto { Key = "hours", Enabled = true } }),
                ExtraFieldsJson = CmsExtraFields.Serialize(new[]
                {
                    new CmsExtraFieldDto { Key = "select1", Enabled = true, Label = "Services", SelectType = "checkboxes", Options = "ffl, FFL transfers | gs, Gunsmith" },
                    new CmsExtraFieldDto { Key = "yn2", Enabled = true, Label = "Range" },
                    new CmsExtraFieldDto { Key = "alt5", Enabled = false, Label = "Hidden slot" },
                }, CmsExtraFields.EntryCatalog),
                HoursTimezone = "America/New_York",
            };
            var file = new Media { OriginalFileName = "photo.jpg", SeoFileName = "photo", AssetKey = "k", Url = "/uploads/photo.jpg", MimeType = "image/jpeg" };
            db.Media.Add(file);
            db.CMSComponents.Add(comp);
            db.CMSComponentEntries.Add(new CMSComponentEntry
            {
                Component = comp, Name = "Main store", Slug = "main", IsActive = true, Body = "<p>Secret</p>", ImageMedia = file,
                Address1 = "1 Main St", City = "Roanoke", State = "VA", Zip = "24011",
                HoursJson = CmsHours.Serialize(new[] { new CmsHoursDto { Day = "monday", Start = "09:00", End = "17:00" } }),
                ExtraJson = CmsExtraFields.SerializeValues(new Dictionary<string, string?> { ["select1"] = "ffl,gs", ["yn2"] = "1", ["alt5"] = "x" }, CmsExtraFields.EntryCatalog),
            });
            await db.SaveChangesAsync();
            mediaId = file.Id;
        }

        using (var db = NewContext())
        {
            var open = await new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntryQuery("locations", "main"), CancellationToken.None);
            Assert.False(open.AccessDenied);
            Assert.Equal("Roanoke", open.City);
            Assert.Equal("09:00", open.Hours.Single(h => h.Day == "monday").Start);
            Assert.Equal("America/New_York", open.HoursTimezone);
            Assert.Equal("FFL transfers, Gunsmith", open.ExtraFields.Single(x => x.Key == "select1").Display);
            Assert.Equal("Yes", open.ExtraFields.Single(x => x.Key == "yn2").Display);
            Assert.DoesNotContain(open.ExtraFields, x => x.Key == "alt5");
        }

        using (var db = NewContext())
        {
            var comp = db.CMSComponents.Single(c => c.Alias == "locations");
            comp.SecurityLevel = CmsComponentSecurity.FilesOnly;
            comp.SecurityCheckName = "access";
            comp.SecurityDeniedMessage = "Members only";
            await db.SaveChangesAsync();
        }

        using (var db = NewContext())
        {
            var handler = new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies());
            var files = await handler.Handle(new GetPublicCmsComponentEntryQuery("locations", "main"), CancellationToken.None);
            Assert.True(files.FilesRestricted);
            Assert.False(files.AccessDenied);
            Assert.Null(files.ImageUrl);
            Assert.Equal("<p>Secret</p>", files.Body);
            Assert.Equal("Members only", files.DeniedMessage);

            var member = await new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies(("access", "yes")))
                .Handle(new GetPublicCmsComponentEntryQuery("locations", "main"), CancellationToken.None);
            Assert.False(member.FilesRestricted);
            Assert.Equal("/uploads/photo.jpg", member.ImageUrl);
        }

        using (var db = NewContext())
        {
            db.CMSComponents.Single(c => c.Alias == "locations").SecurityLevel = CmsComponentSecurity.AllEntries;
            await db.SaveChangesAsync();
        }

        using (var db = NewContext())
        {
            var denied = await new GetPublicCmsComponentEntryQueryHandler(db, new FixedClock(Now), new FakeRequestCookies())
                .Handle(new GetPublicCmsComponentEntryQuery("locations", "main"), CancellationToken.None);
            Assert.True(denied.AccessDenied);
            Assert.Equal("Main store", denied.Name);
            Assert.Null(denied.Body);
            Assert.Null(denied.City);
            Assert.Empty(denied.ExtraFields);
            Assert.Empty(denied.Hours);
        }
    }

    [Fact]
    public async Task Sub_component_entries_belong_to_a_parent_entry()
    {
        Guid parentComp, childComp, parentEntry;
        using (var db = NewContext())
        {
            var p = new CMSComponent { Name = "Stores", Alias = "stores", IsActive = true };
            var c = new CMSComponent { Name = "Staff", Alias = "staff", IsActive = true, Parent = p };
            var e = new CMSComponentEntry { Component = p, Name = "Roanoke", IsActive = true };
            db.CMSComponents.AddRange(p, c);
            db.CMSComponentEntries.Add(e);
            await db.SaveChangesAsync();
            (parentComp, childComp, parentEntry) = (p.Id, c.Id, e.Id);
        }

        using (var db = NewContext())
        {
            var save = new SaveCmsComponentEntryCommandHandler(db);
            await Assert.ThrowsAsync<ConflictException>(() => save.Handle(new SaveCmsComponentEntryCommand(null, childComp, "Jane"), CancellationToken.None));
            var jane = await save.Handle(new SaveCmsComponentEntryCommand(null, childComp, "Jane", ParentEntryId: parentEntry), CancellationToken.None);
            Assert.Equal(parentEntry, jane.ParentEntryId);
            // An update without the parent keeps it.
            var renamed = await save.Handle(new SaveCmsComponentEntryCommand(jane.Id, childComp, "Jane D."), CancellationToken.None);
            Assert.Equal(parentEntry, renamed.ParentEntryId);

            var menu = await new GetCmsComponentMenuQueryHandler(db).Handle(new GetCmsComponentMenuQuery(), CancellationToken.None);
            Assert.DoesNotContain(menu, m => m.Alias == "staff");
            var parent = await new GetCmsComponentQueryHandler(db).Handle(new GetCmsComponentQuery(Id: parentComp), CancellationToken.None);
            Assert.Equal(new[] { "staff" }, parent.Children.Select(x => x.Alias));

            // A component can't become a child of its own sub-component.
            await Assert.ThrowsAsync<ConflictException>(() => new SaveCmsComponentCommandHandler(db)
                .Handle(new SaveCmsComponentCommand(parentComp, "Stores", "stores", ParentId: childComp), CancellationToken.None));
        }
    }
}
