/* =====================================================================================
 PHP data migration - M01 Setup. Needs 00_Prepare. Safe to re-run (inserts what is missing,
 refreshes the PHP-owned values of rows it matched).

 store, domain/branding, customer groups, email templates, shipping methods, tax rates, settings.
 Not moved here (enter in admin, values are in php_archive.settings): gateway / carrier / Avalara /
 eBay / Google credentials (they must be encrypted by the app's Credential Vault), and anything
 without a .NET setting yet. The report at the end lists every non-empty PHP setting and its fate.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @store uniqueidentifier = (SELECT StoreId FROM php_archive._ctx);

/* ---- Store ------------------------------------------------------------------------------------ */
INSERT dbo.Stores (Id, Name, DisplayName, Hours, ContactEmail, ContactPhone, OperatingHoursJson, TimeZone, CurrencyDisplay, IsEnabled,
                   MaintenanceMode, GuestOrderingEnabled, Deleted, CreatedOnUtc, UpdatedOnUtc, PickupEnabled,
                   CashOnDeliveryEnabled, BankTransferEnabled)
SELECT @store, s.name, php_archive.nz(s.display_name), php_archive.nz(s.hours), php_archive.nz(s.email_support), php_archive.nz(s.customer_service_number), NULL,
       N'America/New_York', N'USD', CASE WHEN s.status = 1 THEN 1 ELSE 0 END, 0, 1, 0,
       ISNULL(php_archive.utc(s.created_at), @now), @now,
       CASE WHEN EXISTS (SELECT 1 FROM php_archive.ecomm_shipping_method WHERE method_type = N'pickup' AND active = 1) THEN 1 ELSE 0 END,
       0, 0
FROM php_archive.ecomm_store s
WHERE s.id = (SELECT MIN(id) FROM php_archive.ecomm_store)
  AND NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE Id = @store);

-- Store Information (PHP /echo/store): display name, hours, phone and support email are PHP-owned, so a re-run refreshes them.
UPDATE st SET DisplayName = php_archive.nz(s.display_name), Hours = php_archive.nz(s.hours),
              ContactPhone = ISNULL(php_archive.nz(s.customer_service_number), st.ContactPhone),
              ContactEmail = ISNULL(php_archive.nz(s.email_support), st.ContactEmail), UpdatedOnUtc = @now
FROM dbo.Stores st
JOIN php_archive.ecomm_store s ON s.id = (SELECT MIN(id) FROM php_archive.ecomm_store)
WHERE st.Id = @store;

/* ---- Branding (one row) ----------------------------------------------------------------------- */
DECLARE @domain nvarchar(255) = (SELECT TOP 1 domain FROM php_archive.domain WHERE env = N'prod' ORDER BY [default] DESC, id);
DECLARE @brand nvarchar(200) = (SELECT TOP 1 display_name FROM php_archive.ecomm_store ORDER BY id);
DECLARE @phone nvarchar(50) = (SELECT TOP 1 php_archive.nz(customer_service_number) FROM php_archive.ecomm_store ORDER BY id);
DECLARE @email nvarchar(255) = (SELECT TOP 1 php_archive.nz(email_support) FROM php_archive.ecomm_store ORDER BY id);

IF EXISTS (SELECT 1 FROM dbo.TenantBrandings)
    UPDATE dbo.TenantBrandings
    SET BrandName = ISNULL(@brand, BrandName), Domain = ISNULL(@domain, Domain),
        SupportEmail = ISNULL(SupportEmail, @email), SupportPhone = ISNULL(SupportPhone, @phone), UpdatedOnUtc = @now;
ELSE
    INSERT dbo.TenantBrandings (Id, BrandName, Domain, SupportEmail, SupportPhone, DefaultLanguage, DisplayTimeZone, CreatedOnUtc, UpdatedOnUtc)
    VALUES (php_archive.gs('tenant', N'branding'), ISNULL(@brand, N'HK Parts'), @domain, @email, @phone, N'en', N'America/New_York', @now, @now);

-- Footer social icons: PHP Settings → Global → Social (codes social_*, Instagram is "socail_instagram" in PHP)
-- -> TenantBrandings.SocialLinksJson {"instagram":"https://…"}. Only filled URLs; Google+ (shut down) is skipped.
-- The live values replace what is there whenever PHP has at least one link.
DECLARE @social nvarchar(max) = (
    SELECT N'{' + STRING_AGG(CONVERT(nvarchar(max), N'"' + x.platform + N'":"' + STRING_ESCAPE(x.url, 'json') + N'"'), N',')
                  WITHIN GROUP (ORDER BY x.sort) + N'}'
    FROM (SELECT CASE g.code WHEN N'social_facebook' THEN N'facebook' WHEN N'social_twitter' THEN N'twitter'
                             WHEN N'social_youtube' THEN N'youtube' WHEN N'socail_instagram' THEN N'instagram'
                             WHEN N'social_instagram' THEN N'instagram' WHEN N'social_pinterest' THEN N'pinterest'
                             WHEN N'social_linkedin' THEN N'linkedin' WHEN N'social_flickr' THEN N'flickr' END AS platform,
                 LTRIM(RTRIM(g.value)) AS url, ISNULL(g.sort, 0) AS sort
          FROM php_archive.settings_global g
          WHERE g.[group] = N'Social' AND ISNULL(g.store_id, 1) = 1 AND php_archive.nz(g.value) IS NOT NULL) x
    WHERE x.platform IS NOT NULL AND x.url LIKE N'http%');
IF @social IS NOT NULL
    UPDATE dbo.TenantBrandings SET SocialLinksJson = @social, UpdatedOnUtc = @now
    WHERE ISNULL(SocialLinksJson, N'') <> @social;

/* ---- Customer groups: match by name, else add ------------------------------------------------- */
-- PHP tax_method 'state' = .NET TaxMethod 4 (same value the seeded groups carry).
UPDATE cg SET IsDefault = CASE WHEN g.[default] = 1 THEN 1 ELSE 0 END, UpdatedOnUtc = @now
FROM dbo.CustomerGroups cg JOIN php_archive.ecomm_customer_group g ON g.name = cg.Name AND cg.Deleted = 0;

INSERT dbo.CustomerGroups (Id, Name, Description, PricingRuleType, DiscountPercent, IsActive, DisplayOrder, Deleted,
                           CreatedOnUtc, UpdatedOnUtc, TaxMethod, IsDefault)
SELECT php_archive.g('ecomm_customer_group', g.id), g.name, NULL, 0, NULL, 1, g.id, 0, ISNULL(php_archive.utc(g.created_at), @now), @now,
       4, CASE WHEN g.[default] = 1 THEN 1 ELSE 0 END
FROM php_archive.ecomm_customer_group g
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerGroups cg WHERE cg.Name = g.name AND cg.Deleted = 0);

-- Map table later modules use: PHP group id -> .NET group id.
IF OBJECT_ID(N'php_archive._map_group') IS NOT NULL DROP TABLE php_archive._map_group;
SELECT g.id AS php_id, cg.Id AS net_id, cg.Name
INTO php_archive._map_group
FROM php_archive.ecomm_customer_group g
CROSS APPLY (SELECT TOP 1 Id, Name FROM dbo.CustomerGroups WHERE Name = g.name AND Deleted = 0 ORDER BY CreatedOnUtc) cg;

/* ---- Email templates -------------------------------------------------------------------------- */
-- PHP bodies use PHP placeholders, so they don't replace the .NET bodies. The subject, sender and on/off
-- switch move onto the matching .NET template; every PHP body is kept as a disabled 'php.*' template.
DECLARE @tpl TABLE (php_type nvarchar(100), net_key nvarchar(100));
INSERT @tpl VALUES (N'New Customer', N'account.registration'), (N'New Order', N'order.confirmation'),
                   (N'Back in Stock', N'back-in-stock'), (N'Change Password', N'account.password-reset'),
                   (N'Order Shipped', N'order.shipped'), (N'Order Cancellation', N'order.cancelled'),
                   (N'Order Credit', N'order.refunded'), (N'Low Stock Notification', N'inventory.low-stock'),
                   (N'Review Notification', N'review.new-notification');
-- 'Order Comment' has no .NET counterpart yet (no order comments feature); its body is kept as php.order-comment.

UPDATE t SET SubjectLine = e.subject, FromName = php_archive.nz(e.from_name), FromEmail = php_archive.nz(e.from_email),
             Enabled = CASE WHEN e.status = 1 THEN 1 ELSE 0 END, UpdatedOnUtc = @now
FROM dbo.EmailTemplates t
JOIN @tpl m ON m.net_key = t.TemplateKey
JOIN php_archive.ecomm_email e ON e.type = m.php_type;

INSERT dbo.EmailTemplates (Id, TemplateKey, Name, SubjectLine, HtmlBody, PlainTextBody, Category, Enabled, IsCritical,
                           Description, CreatedOnUtc, UpdatedOnUtc, FromEmail, FromName)
SELECT php_archive.g('ecomm_email', e.id),
       LEFT(N'php.' + LOWER(REPLACE(e.type, N' ', N'-')), 100), LEFT(N'PHP: ' + e.type, 200), ISNULL(e.subject, N''),
       ISNULL(e.body, N''), NULL, 0, 0, 0,
       LEFT(N'Original PHP template (reference only)' + ISNULL(N'; custom layout ' + php_archive.nz(e.custom_template), N''), 500),
       ISNULL(php_archive.utc(e.created_at), @now), @now, php_archive.nz(e.from_email), php_archive.nz(e.from_name)
FROM php_archive.ecomm_email e
WHERE NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates t WHERE t.Id = php_archive.g('ecomm_email', e.id));

/* ---- Shipping methods: on/off, order and limits onto the matching seeded methods ---------------- */
DECLARE @ship TABLE (php_type nvarchar(50), net_type int);
INSERT @ship VALUES (N'free', 3), (N'flatrate', 0), (N'table', 5), (N'pickup', 6);

UPDATE sm SET IsEnabled = CASE WHEN p.active = 1 THEN 1 ELSE 0 END, DisplayOrder = p.sort,
              Name = ISNULL(php_archive.nz(p.display_name), sm.Name),
              FlatRate = CASE WHEN p.method_type = N'flatrate' THEN p.price ELSE sm.FlatRate END,
              FlatRatePerItem = CASE WHEN p.per_item_order = N'item' THEN 1 ELSE 0 END,
              MinimumOrderAmount = NULLIF(p.min_order_amount, 0),
              ShipToCountries = CASE WHEN p.all_countries = 1 THEN NULL ELSE php_archive.nz(p.specific_countries) END,
              TiersJson = CASE WHEN p.method_type = N'table'
                               THEN (SELECT r.min AS [min], r.max AS [max], r.rate AS [rate] FROM php_archive.ecomm_table_rate r ORDER BY r.min FOR JSON PATH)
                               ELSE sm.TiersJson END,
              TableRateBy = CASE WHEN p.method_type = N'table' THEN CASE WHEN p.per_item_order = N'price' THEN N'Price' ELSE N'Weight' END ELSE sm.TableRateBy END,
              UpdatedOnUtc = @now
FROM dbo.ShippingMethods sm
JOIN @ship m ON m.net_type = sm.MethodType
JOIN php_archive.ecomm_shipping_method p ON p.method_type = m.php_type
WHERE sm.Deleted = 0;

/* ---- Tax rates (state and ZIP tables) --------------------------------------------------------- */
INSERT dbo.TaxStateRates (Id, CountryCode, StateCode, StateName, RatePercent, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_tax_state', t.id), N'US', t.state_abbr, t.state_name, NULLIF(t.rate, 0), ISNULL(php_archive.utc(t.created_at), @now), @now
FROM php_archive.ecomm_tax_state t
WHERE NOT EXISTS (SELECT 1 FROM dbo.TaxStateRates r WHERE r.CountryCode = N'US' AND r.StateCode = t.state_abbr);

UPDATE r SET RatePercent = NULLIF(t.rate, 0), UpdatedOnUtc = @now
FROM dbo.TaxStateRates r JOIN php_archive.ecomm_tax_state t ON r.CountryCode = N'US' AND r.StateCode = t.state_abbr
WHERE ISNULL(r.RatePercent, -1) <> ISNULL(NULLIF(t.rate, 0), -1);

INSERT dbo.TaxZipRates (Id, PostalCode, RatePercent, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_tax_zip', z.id), z.zip, z.rate, ISNULL(php_archive.utc(z.created_at), @now), @now
FROM php_archive.ecomm_tax_zip z
WHERE NOT EXISTS (SELECT 1 FROM dbo.TaxZipRates r WHERE r.PostalCode = z.zip);

/* ---- Settings with a .NET equivalent ---------------------------------------------------------- */
DECLARE @set TABLE (php_code nvarchar(200), net_key nvarchar(200), kind char(1)); -- b = 1/0 -> true/false, s = text, i = number
INSERT @set VALUES
 (N'catalog_use_inventory', N'Catalog.UseInventory', 'b'), (N'catalog_show_out_of_stock', N'Catalog.ShowOutOfStock', 'b'),
 (N'notify_low_stock', N'Catalog.LowStockNotify', 'b'), (N'notify_low_stock_email', N'Catalog.LowStockEmail', 's'),
 (N'catalog_allow_bis_notififcation', N'Catalog.BackInStockNotify', 'b'), (N'catalog_enable_brand_page', N'Catalog.BrandPages', 'b'),
 (N'catalog_allow_backorders', N'Catalog.AllowBackorders', 'b'), (N'catalog_cart_expiration', N'Catalog.CartExpirationMinutes', 'i'),
 (N'catalog_remove_cart_logout', N'Catalog.RemoveCartOnLogout', 'b'),
 (N'review_require_approval', N'Reviews.RequireApproval', 'b'), (N'review_send_notification', N'Reviews.Notify', 'b'),
 (N'review_email_address', N'Reviews.NotifyEmail', 's'), (N'review_allow_images', N'Reviews.AllowImages', 'b'),
 (N'review_allow_video', N'Reviews.AllowVideo', 'b'), (N'catalog_enable_yotpo', N'Yotpo.Enabled', 'b'),
 (N'search_type', N'Search.Type', 's'), (N'search_fuzziness', N'Search.Fuzziness', 'i'),
 (N'search_fields', N'Search.Fields', 's'), (N'search_max', N'Search.MaxResults', 'i'),
 (N'catalog_admin_default_sort', N'Admin.Products.DefaultSort', 's'), (N'catalog_admin_default_sort_dir', N'Admin.Products.DefaultSortDir', 's'),
 (N'catalog_admin_listing_grid', N'Admin.Products.GridFields', 's'),
 (N'order_number_prefix', N'Orders.OrderNumberPrefix', 's'), (N'order_number_length', N'Orders.OrderNumberLength', 'i'),
 (N'order_customer_dashboard_display', N'Orders.CustomerDashboardDays', 'i'),
 (N'firewall_enabled', N'Security.TwoFactor.Enabled', 'b'), (N'firewall_valid_days', N'Security.TwoFactor.ValidDays', 'i'),
 (N'gc_code_length', N'GiftCertificate.CodeLength', 'i'), (N'gc_code_prefix', N'GiftCertificate.CodePrefix', 's');

DECLARE @vals TABLE (net_key nvarchar(200), val nvarchar(max));
INSERT @vals
SELECT m.net_key, CASE m.kind WHEN 'b' THEN CASE WHEN s.value = N'1' THEN N'true' ELSE N'false' END ELSE php_archive.nz(s.value) END
FROM @set m JOIN php_archive.settings s ON s.code = m.php_code
WHERE s.value IS NOT NULL;

UPDATE p SET Value = v.val, UpdatedOnUtc = @now
FROM dbo.PlatformSettings p JOIN @vals v ON v.net_key = p.[Key]
WHERE ISNULL(p.Value, N'') <> ISNULL(v.val, N'');

INSERT dbo.PlatformSettings (Id, [Key], Value, ValueType, Category, Description, IsSensitive, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('setting', v.net_key), v.net_key, v.val, N'string', NULL, NULL, 0, @now, @now
FROM @vals v WHERE NOT EXISTS (SELECT 1 FROM dbo.PlatformSettings p WHERE p.[Key] = v.net_key);

-- System settings (page_/panels_/ctas_): the rows are already seeded with PHP codes; copy live values.
UPDATE ss SET Value = s.value, UpdatedOnUtc = @now
FROM dbo.SystemSettings ss JOIN php_archive.settings_system s ON s.code = ss.Code
WHERE ss.StoreId IS NULL AND ISNULL(ss.Value, N'') <> ISNULL(s.value, N'');

-- Global settings (Settings → Global, PHP settings_global of the first store). The definitions are seeded by
-- the API / db-script 68 with the PHP codes; a PHP row the seed does not know is added as it was. Then the
-- live values are copied. Social URLs are read from Branding (above) and robots.txt from seo.robots-txt
-- (below), so those rows keep no value. meta_image pointed at a PHP theme file (skins/…) that does not exist
-- in .NET, so such a path is not copied.
DECLARE @gs TABLE (code nvarchar(100) PRIMARY KEY, [group] nvarchar(100), group_color nvarchar(20) NULL, sort int, name nvarchar(100),
                   [type] nvarchar(10), size nvarchar(10), restricted bit, helper nvarchar(500) NULL, options nvarchar(max) NULL, value nvarchar(max) NULL);
INSERT @gs
SELECT g.code, LEFT(g.[group], 100), LEFT(php_archive.nz(g.group_color), 20), ISNULL(g.sort, 0), LEFT(g.name, 100),
       CASE WHEN g.[type] IN (N'field', N'area', N'select') THEN g.[type] ELSE N'field' END,
       CASE WHEN g.size = N'full' THEN N'full' ELSE N'half' END, CASE WHEN g.restricted = 1 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(g.helper), 500), php_archive.nz(g.options_select), g.value
FROM php_archive.settings_global g
WHERE g.store_id = (SELECT MIN(store_id) FROM php_archive.settings_global) AND php_archive.nz(g.code) IS NOT NULL;

INSERT dbo.SystemSettings (Id, StoreId, Scope, Restricted, Tab, [Group], GroupColor, Name, Code, Value, Helper, [Type], OptionsSelect, Size, Sort, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('settings_global', g.code), NULL, N'global', g.restricted, N'Global', g.[group], g.group_color, g.name, g.code, NULL,
       g.helper, g.[type], g.options, g.size, g.sort, @now, @now
FROM @gs g
WHERE NOT EXISTS (SELECT 1 FROM dbo.SystemSettings s WHERE s.StoreId IS NULL AND s.Code = g.code);

UPDATE ss SET Value = v.val, UpdatedOnUtc = @now
FROM dbo.SystemSettings ss
CROSS APPLY (SELECT CASE WHEN g.code = N'meta_image' AND g.value LIKE N'skins/%' THEN NULL
                         -- PHP saved the contact list without spaces.
                         WHEN g.code = N'contact_to_email' THEN REPLACE(php_archive.nz(g.value), N' ', N'')
                         ELSE php_archive.nz(g.value) END AS val
             FROM @gs g WHERE g.code = ss.Code) v
WHERE ss.StoreId IS NULL AND ss.Scope = N'global'
  AND ss.Code NOT LIKE N'soc%' AND ss.Code <> N'robots'
  AND ISNULL(ss.Value, N'') <> ISNULL(v.val, N'');

-- PHP Robots.txt -> the SEO robots.txt body (served at /robots.txt).
DECLARE @robots nvarchar(max) = (SELECT php_archive.nz(value) FROM @gs WHERE code = N'robots');
IF @robots IS NOT NULL
BEGIN
    UPDATE dbo.PlatformSettings SET Value = @robots, UpdatedOnUtc = @now
    WHERE [Key] = N'seo.robots-txt' AND ISNULL(Value, N'') <> @robots;
    IF NOT EXISTS (SELECT 1 FROM dbo.PlatformSettings WHERE [Key] = N'seo.robots-txt')
        INSERT dbo.PlatformSettings (Id, [Key], Value, ValueType, Category, Description, IsSensitive, CreatedOnUtc, UpdatedOnUtc)
        VALUES (php_archive.gs('setting', N'seo.robots-txt'), N'seo.robots-txt', @robots, N'string', NULL, NULL, 0, @now, @now);
END

-- First-run setup: a migrated site already has its brand, base currency (USD, seeded) and staff (M02 brings
-- the PHP admins in as SuperAdmin / TenantAdmin), so the setup wizard must not lock the API (423).
UPDATE dbo.PlatformSettings SET Value = LEFT(@brand, 4000), UpdatedOnUtc = @now
WHERE [Key] = N'brand.name' AND @brand IS NOT NULL AND ISNULL(Value, N'') <> @brand;
UPDATE dbo.PlatformSettings SET Value = N'true', UpdatedOnUtc = @now WHERE [Key] = N'setup.completed' AND ISNULL(Value, N'') <> N'true';
IF NOT EXISTS (SELECT 1 FROM dbo.PlatformSettings WHERE [Key] = N'setup.completed')
    INSERT dbo.PlatformSettings (Id, [Key], Value, ValueType, Category, Description, IsSensitive, CreatedOnUtc, UpdatedOnUtc)
    VALUES (NEWID(), N'setup.completed', N'true', N'bool', NULL, NULL, 0, @now, @now);

/* ---- Report ----------------------------------------------------------------------------------- */
EXEC php_archive.check_add 'M01', N'Customer groups mapped', NULL, NULL;
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(*) FROM php_archive.ecomm_customer_group; SELECT @b = COUNT(*) FROM php_archive._map_group;
EXEC php_archive.check_add 'M01', N'Customer groups mapped', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_email; SELECT @b = COUNT(*) FROM dbo.EmailTemplates WHERE TemplateKey LIKE N'php.%';
EXEC php_archive.check_add 'M01', N'PHP email templates kept', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_tax_state; SELECT @b = COUNT(*) FROM dbo.TaxStateRates WHERE CountryCode = N'US';
EXEC php_archive.check_add 'M01', N'State tax rows', @a, @b;
SELECT @a = COUNT(*) FROM @set m JOIN php_archive.settings s ON s.code = m.php_code AND s.value IS NOT NULL;
SELECT @b = COUNT(*) FROM @vals v JOIN dbo.PlatformSettings p ON p.[Key] = v.net_key AND ISNULL(p.Value, N'') = ISNULL(v.val, N'');
EXEC php_archive.check_add 'M01', N'Settings copied to .NET keys', @a, @b;

COMMIT;

-- PHP settings left for admin entry (secrets or no .NET setting yet).
SELECT s.[group], s.code, CASE WHEN s.protect = 1 THEN N'(secret - enter in admin)' ELSE LEFT(s.value, 80) END AS value
FROM php_archive.settings s
WHERE php_archive.nz(s.value) IS NOT NULL
  AND s.code NOT IN (N'catalog_use_inventory', N'catalog_show_out_of_stock', N'notify_low_stock', N'notify_low_stock_email',
      N'catalog_allow_bis_notififcation', N'catalog_enable_brand_page', N'catalog_allow_backorders', N'catalog_cart_expiration',
      N'catalog_remove_cart_logout', N'review_require_approval', N'review_send_notification', N'review_email_address',
      N'review_allow_images', N'review_allow_video', N'catalog_enable_yotpo', N'search_type', N'search_fuzziness', N'search_fields',
      N'search_max', N'catalog_admin_default_sort', N'catalog_admin_default_sort_dir', N'catalog_admin_listing_grid',
      N'order_number_prefix', N'order_number_length', N'order_customer_dashboard_display', N'firewall_enabled',
      N'firewall_valid_days', N'gc_code_length', N'gc_code_prefix')
ORDER BY s.[group], s.code;

SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M01' ORDER BY item;
GO
