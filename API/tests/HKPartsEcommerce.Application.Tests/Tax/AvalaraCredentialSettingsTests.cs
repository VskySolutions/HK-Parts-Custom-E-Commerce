using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Tax;

/// <summary>Integrations → Avalara edits the account only; the site-wide settings belong to Tax → Avalara.</summary>
public class AvalaraCredentialSettingsTests : CatalogTestBase
{
    private static SaveAvalaraCredentialCommand Save(Guid? id = null) =>
        new(id, "Avalara", true, false, "https://sandbox-rest.avatax.com", "2000", "secret-key-1234", "CO");

    [Fact]
    public async Task Saving_an_account_leaves_the_site_wide_settings_alone()
    {
        using var db = NewContext();
        db.TaxProviderConfigurations.Add(new TaxProviderConfiguration
        {
            AvalaraCommitDocuments = false, AvalaraTimeoutSeconds = 5, AvalaraShippingTaxCode = "FR",
        });
        await db.SaveChangesAsync();

        var handler = new SaveAvalaraCredentialCommandHandler(db);
        var created = await handler.Handle(Save(), default);
        await handler.Handle(Save(created.Id) with { CompanyCode = "CO2" }, default);

        using var check = NewContext();
        var config = Assert.Single(check.TaxProviderConfigurations.ToList());
        Assert.False(config.AvalaraCommitDocuments);
        Assert.Equal(5, config.AvalaraTimeoutSeconds);
        Assert.Equal("FR", config.AvalaraShippingTaxCode);
    }

    [Fact]
    public async Task License_key_is_masked_and_blank_on_edit_keeps_it()
    {
        using var db = NewContext();
        var handler = new SaveAvalaraCredentialCommandHandler(db);
        var created = await handler.Handle(Save(), default);
        Assert.NotNull(created.LicenseKeyMasked);
        Assert.DoesNotContain("secret", created.LicenseKeyMasked);

        await handler.Handle(Save(created.Id) with { LicenseKey = null }, default);

        using var check = NewContext();
        Assert.Equal("secret-key-1234", check.AvalaraCredentials.Single(c => c.Id == created.Id).LicenseKey);
    }

    [Fact]
    public async Task Environment_follows_the_service_url()
    {
        using var db = NewContext();
        var handler = new SaveAvalaraCredentialCommandHandler(db);
        var created = await handler.Handle(Save() with { IsProduction = true }, default);
        Assert.False(created.IsProduction);

        var live = await handler.Handle(Save(created.Id) with { BaseUrl = "https://rest.avatax.com/" }, default);
        Assert.True(live.IsProduction);
        Assert.Equal("https://rest.avatax.com", live.BaseUrl);
    }

    [Fact]
    public void Company_code_and_new_license_key_are_required()
    {
        var v = new SaveAvalaraCredentialCommandValidator();
        Assert.True(v.Validate(Save()).IsValid);
        Assert.False(v.Validate(Save() with { CompanyCode = null }).IsValid);
        Assert.False(v.Validate(Save() with { LicenseKey = null }).IsValid);
        Assert.True(v.Validate(Save(Guid.NewGuid()) with { LicenseKey = null }).IsValid);
    }
}
