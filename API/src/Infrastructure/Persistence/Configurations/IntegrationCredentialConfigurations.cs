using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared configuration for every per-integration credential table (<c>Credentials_*</c>): Guid key, the
/// common Active/IsProduction/Name columns, and the soft-delete query filter. Secret columns are marked
/// with <c>[Encrypted]</c> and encrypted at rest by a value converter applied globally in
/// <c>AppDbContext.OnModelCreating</c>, so they are left unbounded (nvarchar(max)) here to fit ciphertext.
/// </summary>
public abstract class IntegrationCredentialConfig<T> : IEntityTypeConfiguration<T>
    where T : IntegrationCredentialBase
{
    protected abstract string TableName { get; }

    public void Configure(EntityTypeBuilder<T> b)
    {
        b.ToTable(TableName);
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.TransactionFeePercent).HasPrecision(5, 2);
        b.HasQueryFilter(x => !x.Deleted);
        ConfigureFields(b);
    }

    /// <summary>Bounds the integration-specific non-secret columns. Encrypted columns are left unbounded.</summary>
    protected virtual void ConfigureFields(EntityTypeBuilder<T> b) { }
}

// ---- Payment gateways ------------------------------------------------------

public sealed class StripeCredentialConfig : IntegrationCredentialConfig<StripeCredential>
{
    protected override string TableName => "Credentials_Stripe";
    protected override void ConfigureFields(EntityTypeBuilder<StripeCredential> b)
    {
        b.Property(x => x.PublishableKey).HasMaxLength(300);
        b.Property(x => x.ReturnUrl).HasMaxLength(500);
        b.Property(x => x.TransactionType).HasMaxLength(20);
        b.Property(x => x.AcceptedCardTypes).HasMaxLength(200);
        b.Property(x => x.MinOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.MaxOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.AllowedCustomerGroupIds).HasMaxLength(2000);
        b.Property(x => x.DefaultOrderStatus).HasMaxLength(20);
    }
}

public sealed class PayPalCredentialConfig : IntegrationCredentialConfig<PayPalCredential>
{
    protected override string TableName => "Credentials_PayPal";
    protected override void ConfigureFields(EntityTypeBuilder<PayPalCredential> b)
    {
        b.Property(x => x.ClientId).HasMaxLength(300);
        b.Property(x => x.ReturnUrl).HasMaxLength(500);
        b.Property(x => x.ApiUsername).HasMaxLength(200);
        b.Property(x => x.BrandName).HasMaxLength(127);
        b.Property(x => x.MinOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.MaxOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.AllowedCustomerGroupIds).HasMaxLength(2000);
        b.Property(x => x.DefaultOrderStatus).HasMaxLength(20);
        b.Ignore(x => x.HasClassicCredentials);
    }
}

public sealed class RazorpayCredentialConfig : IntegrationCredentialConfig<RazorpayCredential>
{
    protected override string TableName => "Credentials_Razorpay";
    protected override void ConfigureFields(EntityTypeBuilder<RazorpayCredential> b)
        => b.Property(x => x.KeyId).HasMaxLength(200);
}

public sealed class SquareCredentialConfig : IntegrationCredentialConfig<SquareCredential>
{
    protected override string TableName => "Credentials_Square";
    protected override void ConfigureFields(EntityTypeBuilder<SquareCredential> b)
    {
        b.Property(x => x.ApplicationId).HasMaxLength(200);
        b.Property(x => x.LocationId).HasMaxLength(100);
        b.Property(x => x.TransactionType).HasMaxLength(20);
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.MinOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.MaxOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.AllowedCustomerGroupIds).HasMaxLength(2000);
        b.Property(x => x.DefaultOrderStatus).HasMaxLength(20);
    }
}

public sealed class AuthorizeNetCredentialConfig : IntegrationCredentialConfig<AuthorizeNetCredential>
{
    protected override string TableName => "Credentials_AuthorizeNet";
    protected override void ConfigureFields(EntityTypeBuilder<AuthorizeNetCredential> b)
    {
        b.Property(x => x.ApplicationLoginId).HasMaxLength(200);
        b.Property(x => x.PublicClientKey).HasMaxLength(200);
        b.Property(x => x.TransactionType).HasMaxLength(20);
        b.Property(x => x.AcceptedCardTypes).HasMaxLength(200);
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.MinOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.MaxOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.AllowedCustomerGroupIds).HasMaxLength(2000);
        b.Property(x => x.DefaultOrderStatus).HasMaxLength(20);
    }
}

/// <summary>Shared columns of the PHP payment methods (display name, limits, groups, status, transaction type).</summary>
public abstract class PaymentMethodCredentialConfig<T> : IntegrationCredentialConfig<T> where T : PaymentMethodCredentialBase
{
    protected override void ConfigureFields(EntityTypeBuilder<T> b)
    {
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.TransactionType).HasMaxLength(20);
        b.Property(x => x.MinOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.MaxOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.AllowedCustomerGroupIds).HasMaxLength(2000);
        b.Property(x => x.DefaultOrderStatus).HasMaxLength(20);
        b.Ignore(x => x.IsConfigured);
    }
}

public sealed class PurchaseOrderCredentialConfig : PaymentMethodCredentialConfig<PurchaseOrderCredential>
{
    protected override string TableName => "Credentials_PurchaseOrder";
}

public sealed class AffirmCredentialConfig : PaymentMethodCredentialConfig<AffirmCredential>
{
    protected override string TableName => "Credentials_Affirm";
    protected override void ConfigureFields(EntityTypeBuilder<AffirmCredential> b)
    {
        base.ConfigureFields(b);
        b.Property(x => x.PublicKey).HasMaxLength(200);
        b.Property(x => x.BaseUrl).HasMaxLength(500);
        b.Property(x => x.JsUrl).HasMaxLength(500);
        b.Property(x => x.ConfirmationUrl).HasMaxLength(500);
        b.Property(x => x.CancelUrl).HasMaxLength(500);
        b.Property(x => x.MerchantName).HasMaxLength(100);
    }
}

public sealed class HostedPciCredentialConfig : PaymentMethodCredentialConfig<HostedPciCredential>
{
    protected override string TableName => "Credentials_HostedPci";
    protected override void ConfigureFields(EntityTypeBuilder<HostedPciCredential> b)
    {
        base.ConfigureFields(b);
        b.Property(x => x.ApiUser).HasMaxLength(200);
        b.Property(x => x.BaseUrl).HasMaxLength(500);
        b.Property(x => x.SiteId).HasMaxLength(100);
        b.Property(x => x.Location).HasMaxLength(100);
        b.Property(x => x.PaymentProfile).HasMaxLength(100);
        b.Property(x => x.AcceptedCardTypes).HasMaxLength(200);
    }
}

public sealed class FortisPayCredentialConfig : PaymentMethodCredentialConfig<FortisPayCredential>
{
    protected override string TableName => "Credentials_FortisPay";
    protected override void ConfigureFields(EntityTypeBuilder<FortisPayCredential> b)
    {
        base.ConfigureFields(b);
        b.Property(x => x.LocationId).HasMaxLength(100);
        b.Property(x => x.DeveloperId).HasMaxLength(100);
        b.Property(x => x.UserId).HasMaxLength(100);
        b.Property(x => x.BaseUrl).HasMaxLength(500);
        b.Property(x => x.StylesheetUrl).HasMaxLength(500);
    }
}

public sealed class CardPointeCredentialConfig : PaymentMethodCredentialConfig<CardPointeCredential>
{
    protected override string TableName => "Credentials_CardPointe";
    protected override void ConfigureFields(EntityTypeBuilder<CardPointeCredential> b)
    {
        base.ConfigureFields(b);
        b.Property(x => x.ApiUsername).HasMaxLength(200);
        b.Property(x => x.MerchantId).HasMaxLength(50);
        b.Property(x => x.Site).HasMaxLength(60);
        b.Property(x => x.CustomCss).HasMaxLength(4000);
        b.Ignore(x => x.Host);
    }
}

// ---- Tax providers ---------------------------------------------------------

public sealed class TaxJarCredentialConfig : IntegrationCredentialConfig<TaxJarCredential>
{
    protected override string TableName => "Credentials_TaxJar";
    protected override void ConfigureFields(EntityTypeBuilder<TaxJarCredential> b)
        => b.Property(x => x.BaseUrl).HasMaxLength(500);
}

public sealed class StripeTaxCredentialConfig : IntegrationCredentialConfig<StripeTaxCredential>
{
    protected override string TableName => "Credentials_StripeTax";
    protected override void ConfigureFields(EntityTypeBuilder<StripeTaxCredential> b)
        => b.Property(x => x.PublishableKey).HasMaxLength(300);
}

public sealed class AvalaraCredentialConfig : IntegrationCredentialConfig<AvalaraCredential>
{
    protected override string TableName => "Credentials_Avalara";
    protected override void ConfigureFields(EntityTypeBuilder<AvalaraCredential> b)
    {
        b.Property(x => x.BaseUrl).HasMaxLength(500);
        b.Property(x => x.AccountId).HasMaxLength(100);
        b.Property(x => x.CompanyCode).HasMaxLength(100);
    }
}

// ---- Shipping carriers -----------------------------------------------------

public sealed class FedExCredentialConfig : IntegrationCredentialConfig<FedExCredential>
{
    protected override string TableName => "Credentials_FedEx";
    protected override void ConfigureFields(EntityTypeBuilder<FedExCredential> b)
    {
        b.Property(x => x.ApiKey).HasMaxLength(300);
        b.Property(x => x.AccountNumber).HasMaxLength(50);
        b.Property(x => x.MeterNumber).HasMaxLength(50);
        // Password is [Encrypted] (ciphertext is longer than the plain value): left as nvarchar(max) like ApiSecret.
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.RateMode).HasMaxLength(20);
        b.Property(x => x.AllowedServices).HasMaxLength(1000);
        b.Property(x => x.FflAllowedServices).HasMaxLength(1000);
        b.Property(x => x.PickupType).HasMaxLength(40);
        b.Property(x => x.ShipToCountries).HasMaxLength(1000);
        b.Property(x => x.HandlingFee).HasPrecision(18, 2);
        b.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.DefaultLengthIn).HasPrecision(9, 2);
        b.Property(x => x.DefaultWidthIn).HasPrecision(9, 2);
        b.Property(x => x.DefaultHeightIn).HasPrecision(9, 2);
    }
}

public sealed class DhlExpressCredentialConfig : IntegrationCredentialConfig<DhlExpressCredential>
{
    protected override string TableName => "Credentials_DHLExpress";
    protected override void ConfigureFields(EntityTypeBuilder<DhlExpressCredential> b)
    {
        b.Property(x => x.ApiKey).HasMaxLength(300);
        b.Property(x => x.AccountNumber).HasMaxLength(50);
    }
}

public sealed class UspsCredentialConfig : IntegrationCredentialConfig<UspsCredential>
{
    protected override string TableName => "Credentials_USPS";
    protected override void ConfigureFields(EntityTypeBuilder<UspsCredential> b)
    {
        b.Property(x => x.ConsumerKey).HasMaxLength(300);
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.PriceType).HasMaxLength(20);
        b.Property(x => x.AllowedDomesticServices).HasMaxLength(1000);
        b.Property(x => x.AllowedInternationalServices).HasMaxLength(1000);
        b.Property(x => x.ShipToCountries).HasMaxLength(1000);
        b.Property(x => x.HandlingFee).HasPrecision(18, 2);
        b.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.DefaultLengthIn).HasPrecision(9, 2);
        b.Property(x => x.DefaultWidthIn).HasPrecision(9, 2);
        b.Property(x => x.DefaultHeightIn).HasPrecision(9, 2);
    }
}

public sealed class FreightviewCredentialConfig : IntegrationCredentialConfig<FreightviewCredential>
{
    protected override string TableName => "Credentials_Freightview";
    protected override void ConfigureFields(EntityTypeBuilder<FreightviewCredential> b)
    {
        b.Property(x => x.OriginType).HasMaxLength(50);
        b.Property(x => x.ContactName).HasMaxLength(200);
        b.Property(x => x.ContactPhone).HasMaxLength(50);
        b.Property(x => x.ContactEmail).HasMaxLength(256);
        b.Property(x => x.PickupInstructions).HasMaxLength(1000);
        b.Property(x => x.DockOpenTime).HasMaxLength(20);
        b.Property(x => x.DockCloseTime).HasMaxLength(20);
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.HandlingFee).HasPrecision(18, 2);
        b.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
        b.Property(x => x.ShipToCountries).HasMaxLength(1000);
    }
}

public sealed class UpsCredentialConfig : IntegrationCredentialConfig<UpsCredential>
{
    protected override string TableName => "Credentials_UPS";
    protected override void ConfigureFields(EntityTypeBuilder<UpsCredential> b)
    {
        b.Property(x => x.MerchantId).HasMaxLength(100);
        b.Property(x => x.ClientId).HasMaxLength(300);
        b.Property(x => x.ApiVersion).HasMaxLength(20);
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.Property(x => x.AllowedServices).HasMaxLength(500);
        b.Property(x => x.FflAllowedServices).HasMaxLength(500);
        b.Property(x => x.PackageType).HasMaxLength(10);
        b.Property(x => x.PickupType).HasMaxLength(10);
        b.Property(x => x.ShipToCountries).HasMaxLength(1000);
        b.Property(x => x.HandlingFee).HasPrecision(18, 2);
        b.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
    }
}

// ---- Communication ---------------------------------------------------------

public sealed class TwilioCredentialConfig : IntegrationCredentialConfig<TwilioCredential>
{
    protected override string TableName => "Credentials_Twilio";
    protected override void ConfigureFields(EntityTypeBuilder<TwilioCredential> b)
    {
        b.Property(x => x.AccountSid).HasMaxLength(200);
        b.Property(x => x.WhatsAppNumber).HasMaxLength(40);
    }
}

// ---- Storage ---------------------------------------------------------------

public sealed class AzureBlobCredentialConfig : IntegrationCredentialConfig<AzureBlobCredential>
{
    protected override string TableName => "Credentials_AzureBlob";
}

// ---- AI ---------------------------------------------------------------------

public sealed class OpenAiCredentialConfig : IntegrationCredentialConfig<OpenAiCredential>
{
    protected override string TableName => "Credentials_OpenAi";
    protected override void ConfigureFields(EntityTypeBuilder<OpenAiCredential> b)
    {
        b.Property(x => x.BaseUrl).HasMaxLength(500);
        b.Property(x => x.Model).HasMaxLength(100);
    }
}
