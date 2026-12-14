using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.SystemSettings;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Infrastructure.Settings;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Common;

/// <summary>System Settings (PHP settings_system): definitions, value saves, store override and cache flush.</summary>
public class SystemSettingsTests : CatalogTestBase
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    private CreateSystemSettingCommand Def(string code, Guid? storeId = null, string? value = null,
        string type = SystemSettingTypes.Field, string? options = null)
        => new(storeId, "Label " + code, code, type, options, "General", "Main", "blue", null,
            SystemSettingSizes.Half, 0, value);

    [Fact]
    public void Parses_php_dropdown_options()
    {
        var opts = SystemSettingOptions.Parse("1, Yes | 0, No | maybe");
        Assert.Equal(3, opts.Count);
        Assert.Equal(new SystemSettingOptionDto("1", "Yes"), opts[0]);
        Assert.Equal(new SystemSettingOptionDto("maybe", "maybe"), opts[2]);
    }

    [Fact]
    public void Validator_rejects_bad_code_and_select_without_options()
    {
        var v = new CreateSystemSettingCommandValidator();
        Assert.False(v.Validate(Def("Bad Code")).IsValid);
        Assert.False(v.Validate(Def("pick_one", type: SystemSettingTypes.Select)).IsValid);
        Assert.True(v.Validate(Def("pick_one", type: SystemSettingTypes.Select, options: "a, A")).IsValid);
    }

    [Fact]
    public async Task Store_value_overrides_default_and_save_flushes_cache()
    {
        Guid storeId;
        using (var ctx = NewContext())
        {
            var store = new Store { Name = "Sys Store", IsEnabled = true };
            ctx.Stores.Add(store);
            await ctx.SaveChangesAsync();
            storeId = store.Id;

            var svc = new SystemSettingsService(ctx, _cache);
            await new CreateSystemSettingCommandHandler(ctx, svc).Handle(Def("site_banner", value: "default"), default);
            await new CreateSystemSettingCommandHandler(ctx, svc).Handle(Def("only_default", value: "x"), default);
            await new CreateSystemSettingCommandHandler(ctx, svc).Handle(Def("site_banner", storeId, "store"), default);

            Assert.Equal("default", await svc.GetAsync("site_banner"));
            Assert.Equal("store", await svc.GetAsync("site_banner", storeId));
            Assert.Equal("x", await svc.GetAsync("only_default", storeId));

            var save = new SaveSystemSettingValuesCommandHandler(ctx, svc,
                new FakeCurrentUser { Email = "admin@test" }, new FixedClock(DateTime.UtcNow), new InMemorySettingsService());
            await save.Handle(new SaveSystemSettingValuesCommand(null,
                new Dictionary<string, string?> { ["site_banner"] = "  changed  " }), default);

            Assert.Equal("changed", await svc.GetAsync("site_banner"));
            Assert.True(await ctx.SettingsChangeHistory.AnyAsync(h => h.SettingKey == "system.site_banner" && h.NewValue == "changed"));

            var unknown = () => save.Handle(new SaveSystemSettingValuesCommand(null,
                new Dictionary<string, string?> { ["nope"] = "1" }), default);
            await Assert.ThrowsAsync<NotFoundException>(unknown);
        }
    }

    [Fact]
    public async Task Duplicate_code_in_same_scope_conflicts_and_copy_fills_missing_store_rows()
    {
        using var ctx = NewContext();
        var store = new Store { Name = "Copy Store", IsEnabled = true };
        ctx.Stores.Add(store);
        await ctx.SaveChangesAsync();

        var svc = new SystemSettingsService(ctx, _cache);
        var create = new CreateSystemSettingCommandHandler(ctx, svc);
        await create.Handle(Def("a_code", value: "1"), default);
        await create.Handle(Def("b_code", value: "2"), default);
        await create.Handle(Def("a_code", store.Id, "store"), default);

        var dup = () => create.Handle(Def("a_code"), default);
        await Assert.ThrowsAsync<ConflictException>(dup);

        var added = await new CopySystemSettingsToStoreCommandHandler(ctx, svc)
            .Handle(new CopySystemSettingsToStoreCommand(store.Id), default);
        Assert.Equal(1, added);
        Assert.Equal("store", await svc.GetAsync("a_code", store.Id));
        Assert.Equal("2", await svc.GetAsync("b_code", store.Id));
    }

    [Fact]
    public void Catalog_holds_the_44_php_editor_settings()
    {
        var rows = SystemSettingCatalog.Build();
        Assert.Equal(44, rows.Count);
        Assert.Equal(rows.Count, rows.Select(r => r.Code).Distinct().Count());
        Assert.All(rows, r => Assert.Contains(SystemSettingCatalog.EditorPrefixes, p => r.Code.StartsWith(p)));
        Assert.Equal(17, rows.Count(r => r.Tab == SystemSettingCatalog.ContentTab));
        var hide = rows.Single(r => r.Code == "panels_hide_image2");
        Assert.Equal(SystemSettingTypes.Select, hide.Type);
        Assert.Equal("0", hide.Value);
        var validator = new CreateSystemSettingCommandValidator();
        Assert.All(rows, r => Assert.True(validator.Validate(new CreateSystemSettingCommand(null, r.Name, r.Code, r.Type,
            r.OptionsSelect, r.Tab, r.Group, r.GroupColor, r.Helper, r.Size, r.Sort, r.Value)).IsValid, r.Code));
    }

    [Fact]
    public async Task Store_view_inherits_defaults_save_creates_override_and_reset_removes_it()
    {
        using var ctx = NewContext();
        var store = new Store { Name = "Merge Store", IsEnabled = true };
        ctx.Stores.Add(store);
        await ctx.SaveChangesAsync();

        var svc = new SystemSettingsService(ctx, _cache);
        var create = new CreateSystemSettingCommandHandler(ctx, svc);
        await create.Handle(Def("m_label", value: "Default label"), default);
        await create.Handle(Def("m_other", value: "keep"), default);

        // Store with no rows of its own still lists every default, marked inherited.
        var view = await new GetSystemSettingsQueryHandler(ctx, new FakeCurrentUser(), new InMemorySettingsService()).Handle(new GetSystemSettingsQuery(store.Id), default);
        var label = view.Single(s => s.Code == "m_label");
        Assert.True(label.Inherited);
        Assert.False(label.OverridesDefault);

        var save = new SaveSystemSettingValuesCommandHandler(ctx, svc, new FakeCurrentUser(), new FixedClock(DateTime.UtcNow), new InMemorySettingsService());
        view = await save.Handle(new SaveSystemSettingValuesCommand(store.Id, new Dictionary<string, string?>
        {
            ["m_label"] = "Store label",
            ["m_other"] = "keep", // unchanged inherited value: no override row
        }), default);

        Assert.True(view.Single(s => s.Code == "m_label").OverridesDefault);
        Assert.True(view.Single(s => s.Code == "m_other").Inherited);
        Assert.False(await ctx.SystemSettings.AnyAsync(s => s.StoreId == store.Id && s.Code == "m_other"));
        Assert.Equal("Store label", await svc.GetAsync("m_label", store.Id));
        Assert.Equal("Default label", await svc.GetAsync("m_label"));

        // Editing the default definition carries over to the store override (value kept).
        var defaultRow = await ctx.SystemSettings.AsNoTracking().SingleAsync(s => s.StoreId == null && s.Code == "m_label");
        await new UpdateSystemSettingCommandHandler(ctx, svc).Handle(new UpdateSystemSettingCommand(defaultRow.Id,
            "Renamed", "m_label", SystemSettingTypes.Field, null, "General", "Main", "blue", "help", SystemSettingSizes.Full, 3), default);
        var overrideRow = await ctx.SystemSettings.AsNoTracking().SingleAsync(s => s.StoreId == store.Id && s.Code == "m_label");
        Assert.Equal("Renamed", overrideRow.Name);
        Assert.Equal(SystemSettingSizes.Full, overrideRow.Size);
        Assert.Equal("Store label", overrideRow.Value);

        view = await new ResetSystemSettingValueCommandHandler(ctx, svc, new FakeCurrentUser(), new FixedClock(DateTime.UtcNow), new InMemorySettingsService())
            .Handle(new ResetSystemSettingValueCommand(store.Id, "m_label"), default);
        Assert.True(view.Single(s => s.Code == "m_label").Inherited);
        Assert.Equal("Default label", await svc.GetAsync("m_label", store.Id));
    }

    [Fact]
    public async Task Editor_field_settings_return_only_filled_editor_codes()
    {
        using var ctx = NewContext();
        var svc = new SystemSettingsService(ctx, _cache);
        var create = new CreateSystemSettingCommandHandler(ctx, svc);
        await create.Handle(Def("panels_caption_label", value: "Headline"), default);
        await create.Handle(Def("ctas_class_helper"), default); // blank: left out
        await create.Handle(Def("unrelated_code", value: "x"), default);

        var fields = await new GetEditorFieldSettingsQueryHandler(svc).Handle(new GetEditorFieldSettingsQuery(), default);
        Assert.Equal("Headline", fields["panels_caption_label"]);
        Assert.False(fields.ContainsKey("ctas_class_helper"));
        Assert.False(fields.ContainsKey("unrelated_code"));
    }
}
