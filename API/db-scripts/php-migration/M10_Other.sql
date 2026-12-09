/* =====================================================================================
 PHP data migration - M10 FFL directory, geocodes, eBay, import batches, inventory audit.
 Needs 00_Prepare, M02, M03. Safe to re-run.

 ffl_database (+ dealer_data) -> FflDealers; geocode_cache -> ZipGeocodes (all rows are ZIP-only);
 ebay_category -> EbayCategories; ebay_listing -> EbayListings (PHP status 0 new / 1 active / 2 ended =
 the .NET enum); ecomm_data_batch(+_error) -> DataBatches / DataBatchErrors; inventory_audit_log ->
 InventoryAuditLogs. referral_link / referral_visit are empty on live.
 Everything else (analytics sessions, carts/quotes, search terms, logs, Laravel tables) is in php_archive.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @store uniqueidentifier = (SELECT StoreId FROM php_archive._ctx);

/* ---- FFL dealer directory ---------------------------------------------------------------------- */
INSERT dbo.FflDealers (Id, [Key], LicRegn, LicDist, LicCnty, LicType, LicXprdte, LicSeqn, LicenseName, BusinessName, PremiseStreet, PremiseCity,
       PremiseState, PremiseZipCode, MailStreet, MailCity, MailState, MailZipCode, VoicePhone, Latitude, Longitude, IsActive, LastImportedOnUtc,
       AllowsTransfers, LastTransferFee, AverageReviewRating, DealerDataUpdatedOnUtc, CreatedOnUtc, UpdatedOnUtc, IsManual)
SELECT php_archive.g('ffl_database', f.id), LEFT(f.[key], 20), LEFT(ISNULL(f.lic_regn, N''), 2), LEFT(ISNULL(f.lic_dist, N''), 3), LEFT(ISNULL(f.lic_cnty, N''), 5),
       LEFT(ISNULL(f.lic_type, N''), 3), LEFT(ISNULL(f.lic_xprdte, N''), 4), LEFT(ISNULL(f.lic_seqn, N''), 10),
       LEFT(php_archive.nz(f.license_name), 255), LEFT(php_archive.nz(f.business_name), 255), LEFT(php_archive.nz(f.premise_street), 200),
       LEFT(php_archive.nz(f.premise_city), 100), LEFT(php_archive.nz(f.premise_state), 50), LEFT(php_archive.nz(f.premise_zip_code), 20),
       LEFT(php_archive.nz(f.mail_street), 200), LEFT(php_archive.nz(f.mail_city), 100), LEFT(php_archive.nz(f.mail_state), 50), LEFT(php_archive.nz(f.mail_zip_code), 20),
       LEFT(php_archive.nz(f.voice_phone), 30), TRY_CONVERT(float, f.latitude), TRY_CONVERT(float, f.longitude), 1,
       ISNULL(php_archive.utc(f.updated_at), @now),
       CASE WHEN d.allows_transfers IS NULL THEN NULL WHEN d.allows_transfers = 1 THEN 1 ELSE 0 END, d.last_transfer_fee, d.average_review_rating,
       php_archive.utc(d.updated_at), ISNULL(php_archive.utc(f.created_at), @now), ISNULL(php_archive.utc(f.updated_at), @now), 0
FROM php_archive.ffl_database f
OUTER APPLY (SELECT TOP 1 * FROM php_archive.dealer_data dd WHERE dd.ffl_database_id = f.id OR dd.[key] = f.[key] ORDER BY dd.updated_at DESC) d
WHERE php_archive.nz(f.[key]) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.FflDealers x WHERE x.[Key] = LEFT(f.[key], 20));

/* ---- ZIP geocodes ------------------------------------------------------------------------------ */
INSERT dbo.ZipGeocodes (Id, Zip, Latitude, Longitude, Source, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('zip', z.zip5), z.zip5, z.lat, z.lng, N'php-geocode-cache', z.created, z.created
FROM (
    SELECT LEFT(LTRIM(g.zip), 10) AS zip5, TRY_CONVERT(float, g.latitude) AS lat, TRY_CONVERT(float, g.longitude) AS lng,
           ISNULL(php_archive.utc(g.created_at), @now) AS created,
           ROW_NUMBER() OVER (PARTITION BY LEFT(LTRIM(g.zip), 10) ORDER BY g.updated_at DESC, g.id DESC) AS rn
    FROM php_archive.geocode_cache g
    WHERE php_archive.nz(g.zip) IS NOT NULL AND TRY_CONVERT(float, g.latitude) IS NOT NULL AND TRY_CONVERT(float, g.longitude) IS NOT NULL
) z
WHERE z.rn = 1 AND NOT EXISTS (SELECT 1 FROM dbo.ZipGeocodes x WHERE x.Zip = z.zip5);

/* ---- eBay ---------------------------------------------------------------------------------------- */
INSERT dbo.EbayCategories (CategoryId, ParentCategoryId, Name, Level, IsLeaf, TreeVersion)
SELECT c.cid, NULLIF(CASE WHEN c.pid = c.cid THEN NULL ELSE c.pid END, N''), LEFT(c.CategoryName, 200), ISNULL(c.CategoryLevel, 1),
       CASE WHEN EXISTS (SELECT 1 FROM php_archive.ebay_category k WHERE CONVERT(nvarchar(20), k.CategoryParentID) = c.cid AND CONVERT(nvarchar(20), k.CategoryID) <> c.cid) THEN 0 ELSE 1 END,
       N'php'
FROM (SELECT CONVERT(nvarchar(20), e.CategoryID) AS cid, CONVERT(nvarchar(20), e.CategoryParentID) AS pid, e.CategoryName, e.CategoryLevel,
             ROW_NUMBER() OVER (PARTITION BY e.CategoryID ORDER BY e.id DESC) AS rn
      FROM php_archive.ebay_category e) c
WHERE c.rn = 1 AND NOT EXISTS (SELECT 1 FROM dbo.EbayCategories x WHERE x.CategoryId = c.cid);

INSERT dbo.EbayListings (Id, StoreId, ProductId, Sku, CategoryId, Status, Title, Subtitle, Description, Price, Quantity, QuantitySold, ConditionId,
       PaymentPolicyId, FulfillmentPolicyId, ReturnPolicyId, OfferId, EbayListingIdExternal, LastError, PublishedAtUtc, LastSyncedAtUtc, EndedAtUtc,
       CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ebay_listing', l.id), @store, php_archive.g('ecomm_product', l.product_id), LEFT(ISNULL(php_archive.nz(l.SKU), N''), 50),
       LEFT(ISNULL(CONVERT(nvarchar(20), l.category_id), N''), 20), CASE WHEN l.status IN (0, 1, 2) THEN l.status ELSE 0 END,
       LEFT(ISNULL(php_archive.nz(l.Title), N''), 80), LEFT(php_archive.nz(l.Subtitle), 55), php_archive.nz(l.Description), ISNULL(l.StartPrice, 0),
       ISNULL(l.Quantity, 0), ISNULL(l.QuantitySold, 0), LEFT(CONVERT(nvarchar(20), l.ConditionID), 20),
       LEFT(php_archive.nz(l.payment_profile_id), 40), LEFT(php_archive.nz(l.shipping_profile_id), 40), LEFT(php_archive.nz(l.return_profile_id), 40),
       NULL, LEFT(php_archive.nz(CONVERT(nvarchar(40), l.item_id)), 40), NULL,
       CASE WHEN php_archive.nz(CONVERT(nvarchar(40), l.item_id)) IS NOT NULL THEN php_archive.utc(l.created_at) END, NULL,
       CASE WHEN l.status = 2 THEN php_archive.utc(l.updated_at) END,
       ISNULL(php_archive.utc(l.created_at), @now), ISNULL(php_archive.utc(l.updated_at), @now)
FROM php_archive.ebay_listing l
WHERE EXISTS (SELECT 1 FROM dbo.Products p WHERE p.Id = php_archive.g('ecomm_product', l.product_id))
  AND NOT EXISTS (SELECT 1 FROM dbo.EbayListings x WHERE x.Id = php_archive.g('ebay_listing', l.id));

/* ---- Import batches, inventory audit ------------------------------------------------------------ */
INSERT dbo.DataBatches (Id, Type, FileName, Status, Processed, Updated, Skipped, Summary, StartedBy, StartedOnUtc, FinishedOnUtc)
SELECT php_archive.g('ecomm_data_batch', b.id), LEFT(ISNULL(b.type, N''), 50), LEFT(php_archive.nz(b.[file]), 260),
       CASE WHEN b.status = 1 THEN 1 WHEN b.status = 0 THEN 0 ELSE 2 END, ISNULL(b.processed, 0), 0, 0, N'Imported from PHP', NULL,
       ISNULL(php_archive.utc(b.created_at), @now), CASE WHEN b.status = 1 THEN php_archive.utc(b.updated_at) END
FROM php_archive.ecomm_data_batch b
WHERE NOT EXISTS (SELECT 1 FROM dbo.DataBatches x WHERE x.Id = php_archive.g('ecomm_data_batch', b.id));

INSERT dbo.DataBatchErrors (Id, DataBatchId, Row, Sku, Message)
SELECT php_archive.g('ecomm_data_batch_error', e.id), php_archive.g('ecomm_data_batch', e.batch_id), ISNULL(e.row, 0), LEFT(php_archive.nz(e.sku), 100),
       LEFT(ISNULL(php_archive.nz(e.error), N''), 1000)
FROM php_archive.ecomm_data_batch_error e
WHERE EXISTS (SELECT 1 FROM dbo.DataBatches b WHERE b.Id = php_archive.g('ecomm_data_batch', e.batch_id))
  AND NOT EXISTS (SELECT 1 FROM dbo.DataBatchErrors x WHERE x.Id = php_archive.g('ecomm_data_batch_error', e.id));

INSERT dbo.InventoryAuditLogs (Id, ProductId, ProductVariantId, StoreId, OldQty, NewQty, OldPrice, NewPrice, Action, ScannedCode, Notes, CreatedOnUtc,
       UpdatedOnUtc, ClientIp, MatchedBy, Source, UserAgent, RmaId)
SELECT php_archive.g('inventory_audit_log', a.id), php_archive.g('ecomm_product', a.product_id), NULL, @store, a.old_qty, a.new_qty, a.old_price, a.new_price,
       CASE a.action WHEN N'qty_update' THEN 1 WHEN N'price_update' THEN 2 ELSE 3 END, NULL,
       LEFT(CONCAT_WS(N' ', php_archive.nz(a.notes), N'(PHP admin ' + CONVERT(nvarchar(10), a.admin_id) + N')'), 500),
       ISNULL(php_archive.utc(a.created_at), @now), ISNULL(php_archive.utc(a.updated_at), ISNULL(php_archive.utc(a.created_at), @now)),
       NULL, NULL, 1, NULL, NULL
FROM php_archive.inventory_audit_log a
WHERE EXISTS (SELECT 1 FROM dbo.Products p WHERE p.Id = php_archive.g('ecomm_product', a.product_id))
  AND NOT EXISTS (SELECT 1 FROM dbo.InventoryAuditLogs x WHERE x.Id = php_archive.g('inventory_audit_log', a.id));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(*) FROM php_archive.ffl_database; SELECT @b = COUNT(*) FROM dbo.FflDealers WHERE Id IN (SELECT php_archive.g('ffl_database', id) FROM php_archive.ffl_database);
EXEC php_archive.check_add 'M10', N'FFL dealers', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.dealer_data; SELECT @b = COUNT(*) FROM dbo.FflDealers WHERE AllowsTransfers IS NOT NULL;
EXEC php_archive.check_add 'M10', N'FFL dealer extra data', @a, @b, N'Row 1 is for a dealer no longer in the ATF list (kept in php_archive)';
SELECT @a = COUNT(DISTINCT LEFT(LTRIM(zip), 10)) FROM php_archive.geocode_cache WHERE php_archive.nz(zip) IS NOT NULL; SELECT @b = COUNT(*) FROM dbo.ZipGeocodes WHERE Source = N'php-geocode-cache';
EXEC php_archive.check_add 'M10', N'ZIP geocodes (distinct ZIPs)', @a, @b;
SELECT @a = COUNT(DISTINCT CategoryID) FROM php_archive.ebay_category; SELECT @b = COUNT(*) FROM dbo.EbayCategories WHERE TreeVersion = N'php';
EXEC php_archive.check_add 'M10', N'eBay categories', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ebay_listing l WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = l.product_id);
SELECT @b = COUNT(*) FROM dbo.EbayListings WHERE Id IN (SELECT php_archive.g('ebay_listing', id) FROM php_archive.ebay_listing);
EXEC php_archive.check_add 'M10', N'eBay listings (live products)', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_data_batch; SELECT @b = COUNT(*) FROM dbo.DataBatches WHERE Id IN (SELECT php_archive.g('ecomm_data_batch', id) FROM php_archive.ecomm_data_batch);
EXEC php_archive.check_add 'M10', N'Import batches', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.inventory_audit_log; SELECT @b = COUNT(*) FROM dbo.InventoryAuditLogs WHERE Id IN (SELECT php_archive.g('inventory_audit_log', id) FROM php_archive.inventory_audit_log);
EXEC php_archive.check_add 'M10', N'Inventory audit log', @a, @b;

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M10' ORDER BY item;
GO
