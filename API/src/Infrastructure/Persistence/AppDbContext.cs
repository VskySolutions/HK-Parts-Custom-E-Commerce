using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence;

/// <summary>
/// The single EF Core persistence context for the deployment. Applies audit metadata and converts
/// hard deletes of soft-deletable entities into soft deletes on save.
/// </summary>
public class AppDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService? _currentUser;
    private readonly IDateTimeProvider? _clock;
    private readonly ICredentialProtector? _protector;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ICurrentUserService? currentUser = null,
        IDateTimeProvider? clock = null,
        ICredentialProtector? protector = null)
        : base(options)
    {
        _currentUser = currentUser;
        _clock = clock;
        _protector = protector;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SmtpAccount> SmtpAccounts => Set<SmtpAccount>();
    public DbSet<TenantBranding> TenantBrandings => Set<TenantBranding>();
    public DbSet<SupportedCurrency> SupportedCurrencies => Set<SupportedCurrency>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<DeliveryZone> DeliveryZones => Set<DeliveryZone>();
    public DbSet<AdminAlert> AdminAlerts => Set<AdminAlert>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<TrustedLoginIp> TrustedLoginIps => Set<TrustedLoginIp>();
    public DbSet<TwoFactorLoginCode> TwoFactorLoginCodes => Set<TwoFactorLoginCode>();
    public DbSet<SettingsChangeHistory> SettingsChangeHistory => Set<SettingsChangeHistory>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<EmailQueue> EmailQueue => Set<EmailQueue>();
    public DbSet<MarketingSuppression> MarketingSuppressions => Set<MarketingSuppression>();
    public DbSet<FollowupRule> FollowupRules => Set<FollowupRule>();
    public DbSet<FollowupLog> FollowupLogs => Set<FollowupLog>();
    public DbSet<ApplicationLog> ApplicationLogs => Set<ApplicationLog>();
    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();
    public DbSet<BackgroundTaskLog> BackgroundTaskLogs => Set<BackgroundTaskLog>();
    public DbSet<ContactUs> ContactUsEnquiries => Set<ContactUs>();

    // Central media library (WO-122)
    public DbSet<Media> Media => Set<Media>();
    public DbSet<SeoMetadata> SeoMetadata => Set<SeoMetadata>();

    // Per-integration credential tables (Credentials_*)
    public DbSet<StripeCredential> StripeCredentials => Set<StripeCredential>();
    public DbSet<PayPalCredential> PayPalCredentials => Set<PayPalCredential>();
    public DbSet<RazorpayCredential> RazorpayCredentials => Set<RazorpayCredential>();
    public DbSet<SquareCredential> SquareCredentials => Set<SquareCredential>();
    public DbSet<AuthorizeNetCredential> AuthorizeNetCredentials => Set<AuthorizeNetCredential>();
    public DbSet<PurchaseOrderCredential> PurchaseOrderCredentials => Set<PurchaseOrderCredential>();
    public DbSet<AffirmCredential> AffirmCredentials => Set<AffirmCredential>();
    public DbSet<HostedPciCredential> HostedPciCredentials => Set<HostedPciCredential>();
    public DbSet<FortisPayCredential> FortisPayCredentials => Set<FortisPayCredential>();
    public DbSet<CardPointeCredential> CardPointeCredentials => Set<CardPointeCredential>();
    public DbSet<TaxJarCredential> TaxJarCredentials => Set<TaxJarCredential>();
    public DbSet<OpenAiCredential> OpenAiCredentials => Set<OpenAiCredential>();
    public DbSet<StripeTaxCredential> StripeTaxCredentials => Set<StripeTaxCredential>();
    public DbSet<AvalaraCredential> AvalaraCredentials => Set<AvalaraCredential>();
    public DbSet<FedExCredential> FedExCredentials => Set<FedExCredential>();
    public DbSet<DhlExpressCredential> DhlExpressCredentials => Set<DhlExpressCredential>();
    public DbSet<UspsCredential> UspsCredentials => Set<UspsCredential>();
    public DbSet<UpsCredential> UpsCredentials => Set<UpsCredential>();
    public DbSet<FreightviewCredential> FreightviewCredentials => Set<FreightviewCredential>();
    public DbSet<TwilioCredential> TwilioCredentials => Set<TwilioCredential>();
    public DbSet<AzureBlobCredential> AzureBlobCredentials => Set<AzureBlobCredential>();

    // Catalog (WO-10, WO-11)
    public DbSet<TaxCategory> TaxCategories => Set<TaxCategory>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();
    public DbSet<SpecificationAttribute> SpecificationAttributes => Set<SpecificationAttribute>();
    public DbSet<SpecificationAttributeOption> SpecificationAttributeOptions => Set<SpecificationAttributeOption>();
    public DbSet<ProductPicture> ProductPictures => Set<ProductPicture>();
    public DbSet<CategoryPicture> CategoryPictures => Set<CategoryPicture>();
    public DbSet<TierPrice> TierPrices => Set<TierPrice>();
    public DbSet<ProductRelationship> ProductRelationships => Set<ProductRelationship>();
    public DbSet<ProductTag> ProductTags => Set<ProductTag>();
    public DbSet<ProductTagMapping> ProductTagMappings => Set<ProductTagMapping>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductAttributeMapping> ProductAttributeMappings => Set<ProductAttributeMapping>();
    public DbSet<ProductVariantAttributeValue> ProductVariantAttributeValues => Set<ProductVariantAttributeValue>();
    public DbSet<ProductSpecificationValue> ProductSpecificationValues => Set<ProductSpecificationValue>();
    public DbSet<GroupedProductMember> GroupedProductMembers => Set<GroupedProductMember>();
    public DbSet<ProductDownload> ProductDownloads => Set<ProductDownload>();
    public DbSet<ProductAttachment> ProductAttachments => Set<ProductAttachment>();
    public DbSet<ProductStoreMapping> ProductStoreMappings => Set<ProductStoreMapping>();
    public DbSet<CategoryFilterAttribute> CategoryFilterAttributes => Set<CategoryFilterAttribute>();
    public DbSet<ProductCustomField> ProductCustomFields => Set<ProductCustomField>();
    public DbSet<ProductCustomFieldValue> ProductCustomFieldValues => Set<ProductCustomFieldValue>();

    // Inventory (WO-12)
    public DbSet<InventoryLevel> InventoryLevels => Set<InventoryLevel>();
    public DbSet<InventoryAuditLog> InventoryAuditLogs => Set<InventoryAuditLog>();

    // Customer accounts (WO-20, WO-21)
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<CustomerDocument> CustomerDocuments => Set<CustomerDocument>();
    public DbSet<BlacklistedCustomer> BlacklistedCustomers => Set<BlacklistedCustomer>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();

    // Customer groups + group pricing (WO-22). The group is assigned via Customer.CustomerGroupId.
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();
    public DbSet<CustomerGroupPrice> CustomerGroupPrices => Set<CustomerGroupPrice>();

    // Price rules: automatic catalog discounts + their pre-calculated flat price table.
    public DbSet<PriceRule> PriceRules => Set<PriceRule>();
    public DbSet<PriceRuleCustomerGroup> PriceRuleCustomerGroups => Set<PriceRuleCustomerGroup>();
    public DbSet<PriceRuleCategory> PriceRuleCategories => Set<PriceRuleCategory>();
    public DbSet<PriceRuleProductPrice> PriceRuleProductPrices => Set<PriceRuleProductPrice>();

    // eBay channel: per-store account, listings (+ item specifics), category tree, API log, vehicle fitment.
    public DbSet<EbayAccount> EbayAccounts => Set<EbayAccount>();
    public DbSet<EbayListing> EbayListings => Set<EbayListing>();
    public DbSet<EbayListingAspect> EbayListingAspects => Set<EbayListingAspect>();
    public DbSet<EbayCategory> EbayCategories => Set<EbayCategory>();
    public DbSet<EbayApiLog> EbayApiLogs => Set<EbayApiLog>();
    public DbSet<VehicleFitment> VehicleFitments => Set<VehicleFitment>();

    // Gift certificates + their append-only balance ledger.
    public DbSet<GiftCertificate> GiftCertificates => Set<GiftCertificate>();
    public DbSet<GiftCertificateTransaction> GiftCertificateTransactions => Set<GiftCertificateTransaction>();

    // Customer tax exemption requests (WO-126)
    public DbSet<TaxExemptionRequest> TaxExemptionRequests => Set<TaxExemptionRequest>();
    public DbSet<TaxExemptionRequestDocument> TaxExemptionRequestDocuments => Set<TaxExemptionRequestDocument>();

    // Orders & store fulfilment (WO-51, WO-52)
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLineItem> OrderLineItems => Set<OrderLineItem>();
    public DbSet<OrderShipping> OrderShippings => Set<OrderShipping>();
    public DbSet<OrderAttribute> OrderAttributes => Set<OrderAttribute>();
    public DbSet<OrderAttributeChoice> OrderAttributeChoices => Set<OrderAttributeChoice>();
    public DbSet<OrderAttributeValue> OrderAttributeValues => Set<OrderAttributeValue>();
    public DbSet<ShippingRuleSettings> ShippingRuleSettings => Set<ShippingRuleSettings>();
    public DbSet<ShipStationSettings> ShipStationSettings => Set<ShipStationSettings>();
    public DbSet<ShipStationLog> ShipStationLogs => Set<ShipStationLog>();
    public DbSet<AddressVerificationSettings> AddressVerificationSettings => Set<AddressVerificationSettings>();
    public DbSet<AddressVerificationResult> AddressVerificationResults => Set<AddressVerificationResult>();
    public DbSet<FflDealer> FflDealers => Set<FflDealer>();
    public DbSet<ZipGeocode> ZipGeocodes => Set<ZipGeocode>();
    public DbSet<CheckoutLock> CheckoutLocks => Set<CheckoutLock>();
    public DbSet<CustomerBlacklistEntry> CustomerBlacklistEntries => Set<CustomerBlacklistEntry>();
    public DbSet<CustomerBlacklistHit> CustomerBlacklistHits => Set<CustomerBlacklistHit>();
    public DbSet<CustomerBlacklistEvent> CustomerBlacklistEvents => Set<CustomerBlacklistEvent>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<GuestOrderAccessLog> GuestOrderAccessLogs => Set<GuestOrderAccessLog>();
    public DbSet<StoreManagerAssignment> StoreManagerAssignments => Set<StoreManagerAssignment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentLineItem> ShipmentLineItems => Set<ShipmentLineItem>();
    public DbSet<ShipmentTracking> ShipmentTrackingEvents => Set<ShipmentTracking>();
    public DbSet<Rma> Rmas => Set<Rma>();
    public DbSet<StoreCreditTransaction> StoreCreditTransactions => Set<StoreCreditTransaction>();
    public DbSet<RmaLineItem> RmaLineItems => Set<RmaLineItem>();
    public DbSet<RmaReason> RmaReasons => Set<RmaReason>();
    public DbSet<RmaHistory> RmaHistory => Set<RmaHistory>();
    public DbSet<RmaMessage> RmaMessages => Set<RmaMessage>();
    public DbSet<RmaAttachment> RmaAttachments => Set<RmaAttachment>();

    // Commerce — pricing, cart, shipping, payments, tax (Phase 3)
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<CouponCode> CouponCodes => Set<CouponCode>();
    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<ShippingMethod> ShippingMethods => Set<ShippingMethod>();
    public DbSet<ShippingZone> ShippingZones => Set<ShippingZone>();
    public DbSet<ShippingMethodZoneRate> ShippingMethodZoneRates => Set<ShippingMethodZoneRate>();
    public DbSet<ShippingProviderConfiguration> ShippingProviderConfigurations => Set<ShippingProviderConfiguration>();
    public DbSet<ShippingCarrierSetting> ShippingCarrierSettings => Set<ShippingCarrierSetting>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<TaxProviderConfiguration> TaxProviderConfigurations => Set<TaxProviderConfiguration>();
    public DbSet<TaxStateRate> TaxStateRates => Set<TaxStateRate>();
    public DbSet<TaxZipRate> TaxZipRates => Set<TaxZipRate>();
    public DbSet<TaxLog> TaxLogs => Set<TaxLog>();
    public DbSet<StateNexusAccumulator> StateNexusAccumulators => Set<StateNexusAccumulator>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    // Security config (WO-106)
    public DbSet<RecaptchaConfig> RecaptchaConfigs => Set<RecaptchaConfig>();

    // Webhooks (WO-5)
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookSubscriptionEvent> WebhookSubscriptionEvents => Set<WebhookSubscriptionEvent>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    // Localization (WO-18)
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<ContentTranslation> ContentTranslations => Set<ContentTranslation>();

    // Phase 5 — catalog engagement (WO-14 reviews, WO-58 Q&A)
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<ProductQuestion> ProductQuestions => Set<ProductQuestion>();

    // Phase 5 — CMS / Content & Marketing (WO-54/55/56/96/97/99/105)
    public DbSet<CMSPageGroup> CMSPageGroups => Set<CMSPageGroup>();
    public DbSet<CMSPage> CMSPages => Set<CMSPage>();
    public DbSet<CMSPageDraft> CMSPageDrafts => Set<CMSPageDraft>();
    public DbSet<CMSBlogPost> CMSBlogPosts => Set<CMSBlogPost>();
    public DbSet<CMSBanner> CMSBanners => Set<CMSBanner>();
    public DbSet<CMSProductCollection> CMSProductCollections => Set<CMSProductCollection>();
    public DbSet<CMSProductCollectionItem> CMSProductCollectionItems => Set<CMSProductCollectionItem>();
    public DbSet<CMSHomePageSection> CMSHomePageSections => Set<CMSHomePageSection>();
    public DbSet<CMSCategoryPageConfig> CMSCategoryPageConfigs => Set<CMSCategoryPageConfig>();
    public DbSet<CMSCategoryPinnedProduct> CMSCategoryPinnedProducts => Set<CMSCategoryPinnedProduct>();
    public DbSet<CMSSearchPageContent> CMSSearchPageContents => Set<CMSSearchPageContent>();
    public DbSet<CMSNewsletterSubscription> CMSNewsletterSubscriptions => Set<CMSNewsletterSubscription>();
    // CMS Layout (PHP Layout menu: blocks, panels, CTAs, components, widgets, overlays)
    public DbSet<CMSContentBlock> CMSContentBlocks => Set<CMSContentBlock>();
    public DbSet<CMSMarketingPanel> CMSMarketingPanels => Set<CMSMarketingPanel>();
    public DbSet<CMSCta> CMSCtas => Set<CMSCta>();
    public DbSet<CMSCtaPage> CMSCtaPages => Set<CMSCtaPage>();
    public DbSet<CMSComponent> CMSComponents => Set<CMSComponent>();
    public DbSet<CMSComponentCategory> CMSComponentCategories => Set<CMSComponentCategory>();
    public DbSet<CMSComponentEntry> CMSComponentEntries => Set<CMSComponentEntry>();
    public DbSet<CMSComponentEntryProduct> CMSComponentEntryProducts => Set<CMSComponentEntryProduct>();
    public DbSet<CMSComponentEntryCategory> CMSComponentEntryCategories => Set<CMSComponentEntryCategory>();
    public DbSet<CMSComponentEntryPage> CMSComponentEntryPages => Set<CMSComponentEntryPage>();
    public DbSet<CMSComponentEntryComponentCategory> CMSComponentEntryComponentCategories => Set<CMSComponentEntryComponentCategory>();
    public DbSet<CMSComponentCategoryRelation> CMSComponentCategoryRelations => Set<CMSComponentCategoryRelation>();
    public DbSet<CMSComponentEntryRelation> CMSComponentEntryRelations => Set<CMSComponentEntryRelation>();
    public DbSet<CMSComponentComment> CMSComponentComments => Set<CMSComponentComment>();
    public DbSet<CMSWidget> CMSWidgets => Set<CMSWidget>();
    public DbSet<CMSWidgetPage> CMSWidgetPages => Set<CMSWidgetPage>();
    public DbSet<OverlayCampaign> OverlayCampaigns => Set<OverlayCampaign>();
    public DbSet<OverlayCampaignPage> OverlayCampaignPages => Set<OverlayCampaignPage>();
    public DbSet<Overlay> Overlays => Set<Overlay>();

    // Data carried over from the PHP site
    public DbSet<UrlRedirect> UrlRedirects => Set<UrlRedirect>();
    public DbSet<StockNotification> StockNotifications => Set<StockNotification>();
    public DbSet<ReferralLink> ReferralLinks => Set<ReferralLink>();
    public DbSet<ReferralVisit> ReferralVisits => Set<ReferralVisit>();
    // PHP Tools/Settings parity (customer attributes, spam log, data pump)
    public DbSet<CustomerAttribute> CustomerAttributes => Set<CustomerAttribute>();
    public DbSet<CustomerAttributeChoice> CustomerAttributeChoices => Set<CustomerAttributeChoice>();
    public DbSet<CustomerAttributeValue> CustomerAttributeValues => Set<CustomerAttributeValue>();
    public DbSet<SpamLogEntry> SpamLogEntries => Set<SpamLogEntry>();
    public DbSet<DataBatch> DataBatches => Set<DataBatch>();
    public DbSet<DataBatchError> DataBatchErrors => Set<DataBatchError>();



    // Phase 5 — loyalty points (WO-27)
    public DbSet<CustomerPointsBalance> CustomerPointsBalances => Set<CustomerPointsBalance>();
    public DbSet<PointsTransaction> PointsTransactions => Set<PointsTransaction>();

    // Phase 5 — subscriptions (WO-49)
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Order Settings (PHP parity): order numbers are prefix + a running number, like the old site's order id.
        modelBuilder.HasSequence<long>(Application.Features.Orders.OrderSettingsStore.SequenceName).StartsAt(Application.Features.Orders.OrderSettingsStore.SequenceStart).IncrementsBy(1);

        // Encrypt-at-rest for [Encrypted] string columns (per-integration credential secrets). The
        // converter is applied only when a protector is available — i.e. at runtime, not at design time.
        // It is a string→string conversion, so the column DDL (nvarchar) is identical either way and
        // generated migrations / model-in-sync checks are unaffected. Captured into a local so the cached
        // model closes over the singleton protector rather than a specific (disposable) context instance.
        var protector = _protector;
        if (protector is not null)
        {
            var encryptedConverter = new ValueConverter<string, string>(
                v => protector.Protect(v),
                // TryUnprotect: a secret encrypted under a key this deployment lacks reads as null (not set)
                // rather than throwing out of every query that materializes the row.
                v => protector.TryUnprotect(v)!);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
                foreach (var property in entityType.GetProperties())
                    if (property.ClrType == typeof(string) &&
                        property.PropertyInfo?.IsDefined(typeof(EncryptedAttribute), inherit: false) == true)
                        property.SetValueConverter(encryptedConverter);
        }

        // Every Guid surrogate key is assigned client-side in BaseEntity's initializer, yet EF's
        // convention marks single Guid keys as store-generated (ValueGeneratedOnAdd). That mismatch
        // makes EF mis-classify a NEW child added to a *tracked* parent's collection as Modified
        // (its key is already populated) instead of Added — emitting an UPDATE of a non-existent row
        // that throws DbUpdateConcurrencyException. Declaring these keys client-generated fixes every
        // "load aggregate, mutate children, save" handler (e.g. Set{Categories,Tags,Attributes,
        // TierPrices}, ReplaceProductImages, GenerateVariants). It is a metadata-only change: a Guid
        // PK carries no database default, so the column DDL is identical.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var key = entityType.FindPrimaryKey();
            if (key is { Properties.Count: 1 } && key.Properties[0].ClrType == typeof(Guid))
                key.Properties[0].ValueGenerated = ValueGenerated.Never;
        }

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyAuditInformation();
        return base.SaveChanges();
    }

    private void ApplyAuditInformation()
    {
        var now = _clock?.UtcNow ?? DateTime.UtcNow;
        var userId = _currentUser?.UserId;

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedOnUtc = now;
                    entry.Entity.CreatedById = userId;
                    entry.Entity.UpdatedOnUtc = now;
                    entry.Entity.UpdatedById = userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedOnUtc = now;
                    entry.Entity.UpdatedById = userId;
                    break;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.Deleted = true;
                entry.Entity.DeletedOnUtc = now;
            }
        }
    }
}
