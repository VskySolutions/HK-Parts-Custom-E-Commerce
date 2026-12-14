/* =====================================================================================
 Global Settings (PHP Settings -> Global, settings_global) - migration 20261214101427_AddGlobalSettings.
 Safe to re-run.

 Schema : SystemSettings.Scope ('system' = Settings -> System, 'global' = Settings -> Global; existing rows
          become 'system') and SystemSettings.Restricted (value editable by SuperAdmin only).
 Data   : the 26 built-in global setting definitions (all-stores rows, blank values), the same list the API
          seeds at startup (GlobalSettingCatalog). Existing rows are never touched.
          Social URLs are shown from Branding (TenantBrandings.SocialLinksJson) and robots.txt from the SEO
          setting seo.robots-txt, so their rows here hold no value of their own.
 PHP values are loaded by php-migration/M01_Setup.sql.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101427_AddGlobalSettings'
)
BEGIN
    ALTER TABLE [SystemSettings] ADD [Restricted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101427_AddGlobalSettings'
)
BEGIN
    ALTER TABLE [SystemSettings] ADD [Scope] nvarchar(20) NOT NULL DEFAULT N'system';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101427_AddGlobalSettings'
)
BEGIN
    CREATE INDEX [IX_SystemSettings_Scope] ON [SystemSettings] ([Scope]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101427_AddGlobalSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214101427_AddGlobalSettings', N'9.0.0');
END;

COMMIT;
GO


DECLARE @now datetime2(7) = SYSUTCDATETIME();
DECLARE @defs TABLE (Grp nvarchar(100), Color nvarchar(20) NULL, Sort int, Code nvarchar(100), Name nvarchar(100),
                     [Type] nvarchar(10), Size nvarchar(10), Restricted bit, Helper nvarchar(500) NULL, Options nvarchar(max) NULL);
INSERT @defs VALUES
 (N'Default SEO', N'red', 1, N'meta_title_append', N'Meta Title Always Append', N'field', N'full', 0, N'Added after every page title (with a space), e.g. "| HK Parts Pro".', NULL),
 (N'Default SEO', NULL, 2, N'meta_description', N'Meta Description', N'field', N'full', 0, N'Used on pages that have no meta description of their own.', NULL),
 (N'Default SEO', NULL, 3, N'meta_keywords', N'Meta Keywords', N'field', N'full', 0, N'Used on pages that have no meta keywords of their own.', NULL),
 (N'Default SEO', NULL, 4, N'meta_image', N'Meta Image', N'field', N'full', 0, N'Share image (og:image) for pages without one: an image URL or a site path such as /uploads/…', NULL),
 (N'Default SEO', NULL, 5, N'og_site_name', N'Open Graph Site Name', N'field', N'full', 0, N'og:site_name on every page, e.g. the store name.', NULL),
 (N'General Contact', N'green', 1, N'contact_from_name', N'Contact From Name', N'field', N'full', 0, N'Sender name on the notification emails the website sends to staff.', NULL),
 (N'General Contact', NULL, 2, N'internal_from_email', N'Internal From Email Address', N'field', N'half', 0, N'Use when receiving emails from the admin', NULL),
 (N'General Contact', NULL, 3, N'external_from_email', N'External From Email Address', N'field', N'half', 0, N'Use when sending emails to the public', NULL),
 (N'General Contact', NULL, 4, N'contact_to_email', N'Contact To Email Address', N'field', N'half', 0, N'Who receives website notifications (contact form, comments). Separate several with commas.', NULL),
 (N'Global Script', N'orange', 1, N'scripts_head', N'Head Scripts', N'area', N'full', 1, N'Available Variables: [google_analytics_id] (Always set below and use this variable for google tracking)', NULL),
 (N'Global Script', NULL, 2, N'scripts_footer', N'Footer Scripts', N'area', N'full', 1, N'Available Variables: [google_analytics_id] (Always set below and use this variable for google tracking)', NULL),
 (N'Global Script', NULL, 3, N'scripts_confirm', N'Order Confirmation Scripts', N'area', N'full', 1, N'Available Variables: [order_number], [customer_email], [sub_total], [grand_total], [tax_total], [discount_total], [coupon_code], [google_analytics_id]', NULL),
 (N'Google Analytics', N'purple', 1, N'ga_enabled', N'Enabled', N'select', N'half', 0, N'Loads Google Analytics (gtag.js) with the ID below on every storefront page.', N'1,Enabled|2,Disabled'),
 (N'Google Analytics', NULL, 2, N'ga_id', N'ID', N'field', N'half', 0, N'Measurement ID, e.g. G-XXXXXXXXXX', NULL),
 (N'Google Analytics', NULL, 3, N'ga_ecommerce_enabled', N'Ecommerce Tracking Enabled', N'select', N'half', 0, N'Sends a purchase event with the order lines when an order is placed.', N'1,Enabled|2,Disabled'),
 (N'Google Analytics', NULL, 4, N'ga_ecommerce_sku_level', N'Ecommerce Tracking SKU Level', N'select', N'half', 0, N'For products with options, sets the SKU used to pass into analytics tracking', N'master,Master SKU|sub,Subproduct SKU'),
 (N'Image Default', NULL, 1, N'image_max_width', N'Max Image Width', N'field', N'half', 0, N'1920 is the recommended max, 0 will not optimize images.', NULL),
 (N'Robots', N'orange', 1, N'robots', N'Robots.txt', N'area', N'full', 0, N'Served at /robots.txt (same as SEO → robots.txt). Blank = the built-in default.', NULL),
 (N'Social', N'blue', 1, N'social_facebook', N'Facebook URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 2, N'social_twitter', N'Twitter URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 3, N'social_google', N'Google Plus URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 4, N'social_youtube', N'YouTube URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 5, N'socail_instagram', N'Instagram URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 6, N'social_pinterest', N'Pinterest URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 7, N'social_linkedin', N'LinkedIn URL', N'field', N'half', 0, NULL, NULL),
 (N'Social', NULL, 8, N'social_flickr', N'Flicker URL', N'field', N'half', 0, NULL, NULL);

INSERT dbo.SystemSettings (Id, StoreId, Scope, Restricted, Tab, [Group], GroupColor, Name, Code, Value, Helper, [Type], OptionsSelect, Size, Sort, CreatedOnUtc, UpdatedOnUtc)
SELECT NEWID(), NULL, N'global', d.Restricted, N'Global', d.Grp, d.Color, d.Name, d.Code, NULL, d.Helper, d.[Type], d.Options, d.Size, d.Sort, @now, @now
FROM @defs d
WHERE NOT EXISTS (SELECT 1 FROM dbo.SystemSettings s WHERE s.StoreId IS NULL AND s.Code = d.Code);
GO
