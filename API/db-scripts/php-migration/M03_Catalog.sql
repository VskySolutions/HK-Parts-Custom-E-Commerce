/* =====================================================================================
 PHP data migration - M03 Catalog (doc modules M3 + M4). Needs 00_Prepare, M01, files.js manifest.
 Safe to re-run (inserts what is missing).

 ecomm_brand -> Manufacturers; ecomm_category -> Categories (PHP "Root" = no parent);
 ecomm_product -> Products + SeoMetadata + InventoryLevels + ProductStoreMappings;
 ecomm_custom_attribute(+_choice) -> ProductCustomFields (text) / SpecificationAttributes + options (dropdown);
 product custom_* columns -> ProductCustomFieldValues / ProductSpecificationValues;
 ecomm_product_category / _related -> ProductCategories / ProductRelationships;
 ecomm_product_image -> Media + ProductPictures (only files present in storage; missing names reported);
 ecomm_attachment -> Media + ProductAttachments; slug redirects -> UrlRedirects.
 ecomm_product_bundle has no bundled items (bundled_id empty in every row): nothing to move.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF OBJECT_ID(N'php_archive._files') IS NULL THROW 50000, 'Run "node files.js manifest" first.', 1;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @store uniqueidentifier = (SELECT StoreId FROM php_archive._ctx);
DECLARE @tax uniqueidentifier = (SELECT TaxCategoryId FROM php_archive._ctx);
DECLARE @root int = (SELECT MIN(id) FROM php_archive.ecomm_category WHERE ISNULL(parent, 0) = 0);

/* ---- Manufacturers (PHP brands) --------------------------------------------------------------- */
INSERT dbo.Manufacturers (Id, Name, Description, LogoUrl, Slug, DisplayOrder, IsEnabled, Deleted, CreatedOnUtc, UpdatedOnUtc, LogoMediaId)
SELECT php_archive.g('ecomm_brand', b.id), b.name, php_archive.nz(b.description), NULL, php_archive.nz(b.slug), 0,
       CASE WHEN b.status = 1 THEN 1 ELSE 0 END, 0, ISNULL(php_archive.utc(b.created_at), @now), ISNULL(php_archive.utc(b.updated_at), @now), NULL
FROM php_archive.ecomm_brand b
WHERE NOT EXISTS (SELECT 1 FROM dbo.Manufacturers m WHERE m.Id = php_archive.g('ecomm_brand', b.id));

/* ---- Categories ------------------------------------------------------------------------------- */
INSERT dbo.Categories (Id, Name, Description, ParentId, Slug, DisplayOrder, IsEnabled, Deleted, CreatedOnUtc, UpdatedOnUtc,
                       IsFeatured, ImageAltText, Image2AltText, ShowBrandFilter, ShowInMenu, Summary)
SELECT php_archive.g('ecomm_category', c.id), c.name, LEFT(php_archive.nz(c.description), 2000),
       CASE WHEN c.parent IS NULL OR c.parent = @root OR c.parent = 0 THEN NULL ELSE php_archive.g('ecomm_category', c.parent) END,
       php_archive.nz(c.slug), ISNULL(c.sort, 0), CASE WHEN c.status = 1 THEN 1 ELSE 0 END, 0,
       ISNULL(php_archive.utc(c.created_at), @now), ISNULL(php_archive.utc(c.updated_at), @now),
       0, php_archive.nz(c.image_alt), php_archive.nz(c.image_alt2), 0, CASE WHEN c.menu_display = 1 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(c.summary), 2000)
FROM php_archive.ecomm_category c
WHERE c.id <> @root
  AND NOT EXISTS (SELECT 1 FROM dbo.Categories x WHERE x.Id = php_archive.g('ecomm_category', c.id));

/* ---- Products --------------------------------------------------------------------------------- */
INSERT dbo.Products (Id, Name, Slug, ProductType, ShortDescription, FullDescription, Sku, Price, AllowBackorder, TaxCategoryId,
       ManufacturerId, IsPublished, ReviewsEnabled, DisplayOrder, Deleted, CreatedOnUtc, UpdatedOnUtc, BackorderMessage, Cost,
       FreightClass, Gtin, Height, IsFflRequired, IsHazardous, IsPurchasable, Length, MaxOrderQuantity, MinOrderQuantity, Msrp,
       PackagePieces, PackageType, SaleEndDateUtc, SalePrice, SaleStartDateUtc, StockStatusOverride, TaxCode, Weight, Width,
       ChannelEbay, GiftCertificateOnline, AllowPromotion)
SELECT php_archive.g('ecomm_product', p.id), p.name, php_archive.nz(p.slug),
       CASE t.name WHEN N'grouped' THEN 1 WHEN N'configurable' THEN 2 WHEN N'downloadable' THEN 3 WHEN N'gift_certificate' THEN 4 ELSE 0 END,
       LEFT(php_archive.nz(p.short_description), 1000), php_archive.nz(p.description), php_archive.nz(p.sku), p.price,
       CASE WHEN p.allow_backorder = 1 THEN 1 ELSE 0 END, @tax,
       CASE WHEN EXISTS (SELECT 1 FROM php_archive.ecomm_brand b WHERE b.id = p.brand_id) THEN php_archive.g('ecomm_brand', p.brand_id) END,
       CASE WHEN p.status = 1 THEN 1 ELSE 0 END, 1, 0, 0,
       ISNULL(php_archive.utc(p.created_at), @now), ISNULL(php_archive.utc(p.updated_at), @now),
       LEFT(php_archive.nz(p.backorder_message), 500), p.cost, LEFT(php_archive.nz(p.freight_class), 10),
       LEFT(COALESCE(php_archive.nz(p.gtin), php_archive.nz(p.custom_varchar_15)), 50), NULLIF(p.package_height, 0),
       CASE WHEN p.ffl_required = 1 THEN 1 ELSE 0 END, CASE WHEN p.package_hazardous = 1 THEN 1 ELSE 0 END,
       CASE WHEN p.can_purchase = 0 THEN 0 ELSE 1 END, NULLIF(p.package_length, 0),
       NULLIF(p.max_qty, 0), NULLIF(p.min_qty, 0), NULLIF(p.msrp, 0), ISNULL(NULLIF(p.package_pieces, 0), 1),
       LEFT(php_archive.nz(p.package_type), 50), php_archive.unix(p.sale_end_date), NULLIF(p.sale_price, 0),
       php_archive.unix(p.sale_start_date),  -- Unix time; 2 rows hold broken negative values
       CASE WHEN p.stock_status = 0 THEN 1 END,  -- PHP stock_status 0 = marked out of stock
       LEFT(php_archive.nz(p.tax_code), 50), NULLIF(p.weight, 0), NULLIF(p.package_width, 0),
       CASE WHEN p.channelEbay = 1 THEN 1 ELSE 0 END, CASE WHEN p.gift_certificate_online = 0 THEN 0 ELSE 1 END,
       CASE WHEN p.allow_promotion = 0 THEN 0 ELSE 1 END
FROM php_archive.ecomm_product p
LEFT JOIN php_archive.ecomm_product_type t ON t.id = p.type_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.Products x WHERE x.Id = php_archive.g('ecomm_product', p.id));

-- SEO rows (products, categories, brands) where PHP has any SEO value.
INSERT dbo.SeoMetadata (Id, EntityType, EntityId, MetaTitle, MetaDescription, MetaKeywords, CanonicalUrl, H1, MetaOpenGraph,
                        MetaCustomTags, MetaFooterTags, NoIndex, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('seo', CONCAT(x.et, ':', x.eid)), x.et, x.eid, LEFT(x.mt, 300), LEFT(x.md, 500), LEFT(x.mk, 500), NULL, LEFT(x.h1, 300),
       x.og, x.ct, x.ft, 0, @now, @now
FROM (
    SELECT 1 AS et, php_archive.g('ecomm_product', id) AS eid, php_archive.nz(meta_title) AS mt, php_archive.nz(meta_description) AS md,
           php_archive.nz(meta_keywords) AS mk, php_archive.nz(h1) AS h1, php_archive.nz(meta_open_graph) AS og,
           php_archive.nz(meta_custom_tags) AS ct, php_archive.nz(meta_footer_tags) AS ft
    FROM php_archive.ecomm_product
    UNION ALL
    SELECT 2, php_archive.g('ecomm_category', id), php_archive.nz(meta_title), php_archive.nz(meta_description), php_archive.nz(meta_keywords),
           php_archive.nz(h1), php_archive.nz(meta_open_graph), php_archive.nz(meta_custom_tags), php_archive.nz(meta_footer_tags)
    FROM php_archive.ecomm_category WHERE id <> @root
    UNION ALL
    SELECT 3, php_archive.g('ecomm_brand', id), php_archive.nz(meta_title), php_archive.nz(meta_description), php_archive.nz(meta_keywords),
           php_archive.nz(h1), php_archive.nz(meta_open_graph), php_archive.nz(meta_custom_tags), php_archive.nz(meta_footer_tags)
    FROM php_archive.ecomm_brand
) x
WHERE COALESCE(x.mt, x.md, x.mk, x.h1, x.og, x.ct, x.ft) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.SeoMetadata s WHERE s.EntityType = x.et AND s.EntityId = x.eid);

-- Stock (single store) and store availability.
INSERT dbo.InventoryLevels (Id, ProductId, ProductVariantId, StoreId, StockQuantity, LowStockThreshold, ReservedQuantity, LowStockAlerted, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('inventory', p.id), php_archive.g('ecomm_product', p.id), NULL, @store, ISNULL(p.qty_in_stock, 0), ISNULL(p.notify_low_qty, 0), 0, 0, @now, @now
FROM php_archive.ecomm_product p
WHERE NOT EXISTS (SELECT 1 FROM dbo.InventoryLevels i WHERE i.ProductId = php_archive.g('ecomm_product', p.id) AND i.StoreId = @store AND i.ProductVariantId IS NULL);

INSERT dbo.ProductStoreMappings (Id, ProductId, StoreId)
SELECT DISTINCT php_archive.g('ecomm_product_store', MIN(s.id)), php_archive.g('ecomm_product', s.product_id), @store
FROM php_archive.ecomm_product_store s
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = s.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductStoreMappings m WHERE m.ProductId = php_archive.g('ecomm_product', s.product_id) AND m.StoreId = @store)
GROUP BY s.product_id;

/* ---- Product <-> category, related ------------------------------------------------------------ */
INSERT dbo.ProductCategories (Id, ProductId, CategoryId, DisplayOrder)
SELECT php_archive.g('ecomm_product_category', MIN(pc.id)), php_archive.g('ecomm_product', pc.product_id), php_archive.g('ecomm_category', pc.category_id), MIN(ISNULL(pc.sort, 0))
FROM php_archive.ecomm_product_category pc
WHERE pc.category_id <> @root
  AND EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = pc.product_id)
  AND EXISTS (SELECT 1 FROM php_archive.ecomm_category c WHERE c.id = pc.category_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductCategories x WHERE x.ProductId = php_archive.g('ecomm_product', pc.product_id) AND x.CategoryId = php_archive.g('ecomm_category', pc.category_id))
GROUP BY pc.product_id, pc.category_id;

INSERT dbo.ProductRelationships (Id, ProductId, RelatedProductId, RelationshipType, DisplayOrder, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_product_related', MIN(r.id)), php_archive.g('ecomm_product', r.product_id), php_archive.g('ecomm_product', r.related_id), 0, 0,
       ISNULL(php_archive.utc(MIN(r.created_at)), @now), @now
FROM php_archive.ecomm_product_related r
WHERE r.product_id <> r.related_id
  AND EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.product_id)
  AND EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.related_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRelationships x WHERE x.ProductId = php_archive.g('ecomm_product', r.product_id)
                  AND x.RelatedProductId = php_archive.g('ecomm_product', r.related_id) AND x.RelationshipType = 0)
GROUP BY r.product_id, r.related_id;

/* ---- Custom attributes ------------------------------------------------------------------------ */
-- Dropdowns -> filterable specification attributes (matched by name); text / WYSIWYG -> custom fields (matched by code).
INSERT dbo.SpecificationAttributes (Id, Name, IsFilterable, DisplayOrder, Deleted, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_custom_attribute', a.id), a.name, 1, a.id, 0, ISNULL(php_archive.utc(a.created_at), @now), @now
FROM php_archive.ecomm_custom_attribute a
WHERE a.type = N'dropdown' AND NOT EXISTS (SELECT 1 FROM dbo.SpecificationAttributes s WHERE s.Name = a.name AND s.Deleted = 0);

INSERT dbo.ProductCustomFields (Id, Name, Code, FieldType, IsRequired, IsActive, DisplayOrder, Deleted, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_custom_attribute', a.id), a.name, a.code, CASE WHEN a.type = N'textfield' THEN 0 ELSE 1 END,
       CASE WHEN a.required = 1 THEN 1 ELSE 0 END, CASE WHEN a.active = 1 THEN 1 ELSE 0 END, a.id, 0, ISNULL(php_archive.utc(a.created_at), @now), @now
FROM php_archive.ecomm_custom_attribute a
WHERE a.type <> N'dropdown' AND NOT EXISTS (SELECT 1 FROM dbo.ProductCustomFields f WHERE f.Code = a.code AND f.Deleted = 0);

IF OBJECT_ID(N'php_archive._map_attr') IS NOT NULL DROP TABLE php_archive._map_attr;
SELECT a.id AS php_id, a.field, a.type,
       CASE WHEN a.type = N'dropdown' THEN (SELECT TOP 1 Id FROM dbo.SpecificationAttributes s WHERE s.Name = a.name AND s.Deleted = 0)
            ELSE (SELECT TOP 1 Id FROM dbo.ProductCustomFields f WHERE f.Code = a.code AND f.Deleted = 0) END AS net_id
INTO php_archive._map_attr
FROM php_archive.ecomm_custom_attribute a;

INSERT dbo.SpecificationAttributeOptions (Id, SpecificationAttributeId, Value, DisplayOrder, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_custom_attribute_choice', c.id), m.net_id, c.value, ISNULL(c.sort, 0), @now, @now
FROM php_archive.ecomm_custom_attribute_choice c
JOIN php_archive._map_attr m ON m.php_id = c.attribute_id AND m.type = N'dropdown'
WHERE NOT EXISTS (SELECT 1 FROM dbo.SpecificationAttributeOptions o WHERE o.SpecificationAttributeId = m.net_id AND o.Value = c.value);

-- Unpivot every product's custom_* columns named in ecomm_custom_attribute.
IF OBJECT_ID(N'tempdb..#pv') IS NOT NULL DROP TABLE #pv;
CREATE TABLE #pv (product_id int NOT NULL, attr_id int NOT NULL, val nvarchar(max) NULL);
DECLARE @sql nvarchar(max) = N'INSERT #pv SELECT p.id, v.attr_id, php_archive.nz(v.val) FROM php_archive.ecomm_product p CROSS APPLY (VALUES '
    + (SELECT STRING_AGG(CONVERT(nvarchar(max), CONCAT(N'(', a.id, N', CONVERT(nvarchar(max), p.', QUOTENAME(a.field), N'))')), N', ')
       FROM php_archive.ecomm_custom_attribute a WHERE COL_LENGTH(N'php_archive.ecomm_product', a.field) IS NOT NULL)
    + N') v(attr_id, val) WHERE php_archive.nz(v.val) IS NOT NULL;';
EXEC sp_executesql @sql;

-- Dropdown values not in the PHP choice list are added as options rather than dropped.
INSERT dbo.SpecificationAttributeOptions (Id, SpecificationAttributeId, Value, DisplayOrder, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('spec_option', CONCAT(m.net_id, ':', v.val)), m.net_id, LEFT(v.val, 400), 100, @now, @now
FROM (SELECT DISTINCT attr_id, val FROM #pv) v
JOIN php_archive._map_attr m ON m.php_id = v.attr_id AND m.type = N'dropdown'
WHERE NOT EXISTS (SELECT 1 FROM dbo.SpecificationAttributeOptions o WHERE o.SpecificationAttributeId = m.net_id AND o.Value = v.val);

INSERT dbo.ProductSpecificationValues (Id, ProductId, SpecificationAttributeOptionId)
SELECT php_archive.gs('product_spec', CONCAT(v.product_id, ':', v.attr_id)), php_archive.g('ecomm_product', v.product_id), o.Id
FROM #pv v
JOIN php_archive._map_attr m ON m.php_id = v.attr_id AND m.type = N'dropdown'
CROSS APPLY (SELECT TOP 1 Id FROM dbo.SpecificationAttributeOptions o WHERE o.SpecificationAttributeId = m.net_id AND o.Value = v.val ORDER BY DisplayOrder) o
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductSpecificationValues x WHERE x.ProductId = php_archive.g('ecomm_product', v.product_id) AND x.SpecificationAttributeOptionId = o.Id);

INSERT dbo.ProductCustomFieldValues (Id, ProductId, ProductCustomFieldId, Value)
SELECT php_archive.gs('product_field', CONCAT(v.product_id, ':', v.attr_id)), php_archive.g('ecomm_product', v.product_id), m.net_id, v.val
FROM #pv v
JOIN php_archive._map_attr m ON m.php_id = v.attr_id AND m.type <> N'dropdown'
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductCustomFieldValues x WHERE x.ProductId = php_archive.g('ecomm_product', v.product_id) AND x.ProductCustomFieldId = m.net_id);

/* ---- Product images (M4) ---------------------------------------------------------------------- */
INSERT dbo.Media (Id, OriginalFileName, SeoFileName, AssetKey, MediaType, MimeType, FileSizeBytes, Width, Height, AltText, Title,
                  Caption, Description, Deleted, CreatedOnUtc, UpdatedOnUtc, Url)
SELECT php_archive.g('ecomm_product_image', i.id), i.image,
       LEFT(N'php-product-' + LEFT(i.image, LEN(i.image) - CHARINDEX(N'.', REVERSE(i.image) + N'.')), 380) + N'-' + CONVERT(nvarchar(20), i.id), -- unique: one file can serve several rows
       N'php/product/' + i.image, 0, f.mime, f.size_bytes, NULL, NULL, LEFT(php_archive.nz(i.name), 500), LEFT(php_archive.nz(i.name), 300),
       NULL, NULL, 0, ISNULL(php_archive.utc(i.created_at), @now), @now, N'/uploads/php/product/' + i.image
FROM php_archive.ecomm_product_image i
JOIN php_archive._files f ON f.folder = N'product' AND f.name = i.image
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = i.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.g('ecomm_product_image', i.id));

INSERT dbo.ProductPictures (Id, ProductId, MediaId, DisplayOrder, ProductVariantId)
SELECT php_archive.g('product_picture', i.id), php_archive.g('ecomm_product', i.product_id), php_archive.g('ecomm_product_image', i.id),
       ROW_NUMBER() OVER (PARTITION BY i.product_id ORDER BY i.sort, i.id) - 1, NULL
FROM php_archive.ecomm_product_image i
WHERE EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.g('ecomm_product_image', i.id))
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductPictures x WHERE x.Id = php_archive.g('product_picture', i.id));

/* ---- Attachments ------------------------------------------------------------------------------ */
-- Files must be in the storage download; video links need no file.
INSERT dbo.Media (Id, OriginalFileName, SeoFileName, AssetKey, MediaType, MimeType, FileSizeBytes, AltText, Title, Description,
                  Deleted, CreatedOnUtc, UpdatedOnUtc, Url)
SELECT php_archive.g('ecomm_attachment', a.id),
       COALESCE(php_archive.nz(a.document), a.title), LEFT(N'php-attachment-' + CONVERT(nvarchar(20), a.id), 400),
       CASE WHEN f.name IS NOT NULL THEN N'php/' + f.folder + N'/' + f.name ELSE php_archive.nz(a.youtube) END,
       CASE WHEN f.name IS NOT NULL THEN 2 ELSE 1 END, ISNULL(f.mime, N'video/youtube'), ISNULL(f.size_bytes, 0),
       NULL, LEFT(a.title, 300), php_archive.nz(a.description), 0, ISNULL(php_archive.utc(a.created_at), @now), @now,
       CASE WHEN f.name IS NOT NULL THEN N'/uploads/php/' + f.folder + N'/' + f.name ELSE php_archive.nz(a.youtube) END
FROM php_archive.ecomm_attachment a
OUTER APPLY (SELECT TOP 1 folder, name, mime, size_bytes FROM php_archive._files WHERE name = a.document AND is_private = 0) f
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = a.product_id)
  AND (f.name IS NOT NULL OR php_archive.nz(a.youtube) IS NOT NULL)
  AND NOT EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.g('ecomm_attachment', a.id));

INSERT dbo.ProductAttachments (Id, ProductId, MediaId, Title, DisplayOrder, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('product_attachment', a.id), php_archive.g('ecomm_product', a.product_id), php_archive.g('ecomm_attachment', a.id),
       LEFT(a.title, 300), 0, ISNULL(php_archive.utc(a.created_at), @now), @now
FROM php_archive.ecomm_attachment a
WHERE EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.g('ecomm_attachment', a.id))
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductAttachments x WHERE x.Id = php_archive.g('product_attachment', a.id));

/* ---- URL redirects ---------------------------------------------------------------------------- */
INSERT dbo.UrlRedirects (Id, SourcePath, TargetUrl, StatusCode, IsAutoGenerated, IsActive, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('slug', s.id), LEFT(s.slug, 450), LEFT(s.redirect_to, 2000),
       CASE WHEN s.redirect_type IN (301, 302) THEN s.redirect_type ELSE 301 END, CASE WHEN s.auto_gen = 1 THEN 1 ELSE 0 END, 1,
       ISNULL(php_archive.utc(s.created_at), @now), ISNULL(php_archive.utc(s.updated_at), @now)
FROM php_archive.slug s
WHERE s.type = N'redirect' AND php_archive.nz(s.redirect_to) IS NOT NULL
  AND s.id = (SELECT MIN(id) FROM php_archive.slug x WHERE x.slug = s.slug AND x.type = N'redirect')
  AND NOT EXISTS (SELECT 1 FROM dbo.UrlRedirects r WHERE r.SourcePath = LEFT(s.slug, 450));

/* ---- Report ----------------------------------------------------------------------------------- */
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(*) FROM php_archive.ecomm_product; SELECT @b = COUNT(*) FROM dbo.Products WHERE Id IN (SELECT php_archive.g('ecomm_product', id) FROM php_archive.ecomm_product);
EXEC php_archive.check_add 'M03', N'Products', @a, @b;
SELECT @a = SUM(price) FROM php_archive.ecomm_product; SELECT @b = SUM(Price) FROM dbo.Products WHERE Id IN (SELECT php_archive.g('ecomm_product', id) FROM php_archive.ecomm_product);
EXEC php_archive.check_add 'M03', N'Products: sum of prices', @a, @b;
SELECT @a = SUM(ISNULL(qty_in_stock, 0)) FROM php_archive.ecomm_product; SELECT @b = SUM(StockQuantity) FROM dbo.InventoryLevels WHERE StoreId = @store;
EXEC php_archive.check_add 'M03', N'Stock: total quantity', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_category WHERE id <> @root; SELECT @b = COUNT(*) FROM dbo.Categories WHERE Id IN (SELECT php_archive.g('ecomm_category', id) FROM php_archive.ecomm_category);
EXEC php_archive.check_add 'M03', N'Categories (excl. Root)', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_brand; SELECT @b = COUNT(*) FROM dbo.Manufacturers WHERE Id IN (SELECT php_archive.g('ecomm_brand', id) FROM php_archive.ecomm_brand);
EXEC php_archive.check_add 'M03', N'Brands', @a, @b;
SELECT @a = COUNT(DISTINCT CONCAT(product_id, ':', category_id)) FROM php_archive.ecomm_product_category WHERE category_id <> @root;
SELECT @b = COUNT(*) FROM dbo.ProductCategories WHERE ProductId IN (SELECT php_archive.g('ecomm_product', id) FROM php_archive.ecomm_product);
EXEC php_archive.check_add 'M03', N'Product-category links (excl. Root)', @a, @b;
SELECT @a = COUNT(DISTINCT CONCAT(product_id, ':', related_id)) FROM php_archive.ecomm_product_related r WHERE product_id <> related_id
    AND EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.product_id) AND EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.related_id);
SELECT @b = COUNT(*) FROM dbo.ProductRelationships WHERE ProductId IN (SELECT php_archive.g('ecomm_product', id) FROM php_archive.ecomm_product);
EXEC php_archive.check_add 'M03', N'Related products', @a, @b, N'Links to deleted PHP products stay in php_archive';
SELECT @a = COUNT(*) FROM #pv; SELECT @b = (SELECT COUNT(*) FROM dbo.ProductSpecificationValues) + (SELECT COUNT(*) FROM dbo.ProductCustomFieldValues);
EXEC php_archive.check_add 'M03', N'Custom attribute values', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_product_image; SELECT @b = COUNT(*) FROM dbo.ProductPictures WHERE MediaId IN (SELECT php_archive.g('ecomm_product_image', id) FROM php_archive.ecomm_product_image);
EXEC php_archive.check_add 'M03', N'Product images', @a, @b, N'Difference = file names that do not exist in PHP storage (listed below)';
SELECT @a = COUNT(DISTINCT slug) FROM php_archive.slug WHERE type = N'redirect' AND php_archive.nz(redirect_to) IS NOT NULL;
SELECT @b = COUNT(*) FROM dbo.UrlRedirects u WHERE EXISTS (SELECT 1 FROM php_archive.slug s WHERE s.type = N'redirect' AND u.Id = php_archive.g('slug', s.id));
EXEC php_archive.check_add 'M03', N'URL redirects', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_attachment a WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = a.product_id); SELECT @b = COUNT(*) FROM dbo.ProductAttachments;
EXEC php_archive.check_add 'M03', N'Product attachments', @a, @b, N'All 3 PHP attachments belong to deleted test products (kept in php_archive)';

COMMIT;

SELECT N'image file missing in PHP storage' AS issue, i.product_id, i.image
FROM php_archive.ecomm_product_image i
WHERE NOT EXISTS (SELECT 1 FROM php_archive._files f WHERE f.folder = N'product' AND f.name = i.image);

SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M03' ORDER BY item;
GO
