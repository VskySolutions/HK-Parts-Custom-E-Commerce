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
                new FakeCurrentUser { Email = "admin@test" }, new FixedClock(DateTime.UtcNow));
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
}
