/* =====================================================================================
 PHP data migration - M09 CMS. Needs 00_Prepare, M03, files.js manifest. Safe to re-run.

 db-script 55 already imported the layout content (blocks, panels, CTAs, component entries/categories,
 widgets, overlays) from an earlier PHP snapshot. This script brings those rows up to the live values
 (matched by alias / name) and adds what the snapshot did not have:
   content_pages (store 1) -> CMSPages (+ SeoMetadata, page images -> Media). Live content replaces the
       generic .NET seed text on about-us / contact-us / faq / sitemap / home-page. Slugs are flat in .NET
       ("contact-us/thank-you" -> "thank-you", ParentId = contact-us).
   content_pages_drafts -> CMSPageDrafts; components_relations -> entry links.
 The four .NET seed pages that do not exist on the PHP site (shipping-returns, privacy-policy,
 conditions-of-use, customer-service: placeholder text) are set to Draft so the dev site matches live.
 Finally "/storage/<folder>/" links in content are pointed at "/uploads/php/<folder>/" (files.js copy).
 Not moved (kept in php_archive): store 2's single home page; 7 component categories of the deleted test
 components 8 and 9; 16 entry-product links whose products were deleted in PHP.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);

/* ---- Pages ------------------------------------------------------------------------------------- */
IF OBJECT_ID(N'tempdb..#pg') IS NOT NULL DROP TABLE #pg;
SELECT p.*, LEFT(RIGHT(p.slug, CHARINDEX(N'/', REVERSE(p.slug) + N'/') - 1), 300) AS flat_slug
INTO #pg
FROM php_archive.content_pages p
WHERE ISNULL(p.store_id, 1) = 1;

-- Page images (storage/pages) -> Media.
INSERT dbo.Media (Id, OriginalFileName, SeoFileName, AssetKey, MediaType, MimeType, FileSizeBytes, AltText, Title, Deleted, CreatedOnUtc, UpdatedOnUtc, Url)
SELECT php_archive.gs('page_media', f.name), f.name, LEFT(N'php-pages-' + CONVERT(nvarchar(20), ROW_NUMBER() OVER (ORDER BY f.name)) + N'-' + f.name, 400),
       N'php/pages/' + f.name, 0, f.mime, f.size_bytes, NULL, NULL, 0, @now, @now, N'/uploads/php/pages/' + f.name
FROM php_archive._files f
WHERE f.folder = N'pages'
  AND EXISTS (SELECT 1 FROM #pg p WHERE p.image = f.name OR p.image2 = f.name)
  AND NOT EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('page_media', f.name));

-- Existing pages (same flat slug): take the live values.
UPDATE c SET Title = LEFT(p.name, 300), Body = php_archive.nz(p.body), ShortDescription = php_archive.nz(p.short),
       Template = LEFT(ISNULL(php_archive.nz(p.template), N'1column'), 50), CssClass = LEFT(php_archive.nz(p.class), 200),
       Status = CASE WHEN p.is_active = 1 THEN 1 ELSE 0 END, MenuText = LEFT(php_archive.nz(p.menu_text), 300),
       ShowInTopBar = CASE WHEN p.display_in_menu = 1 THEN 1 ELSE 0 END, DisplayInSitemap = CASE WHEN p.display_in_sitemap = 0 THEN 0 ELSE 1 END,
       CanEdit = CASE WHEN p.can_edit = 0 THEN 0 ELSE 1 END, CanDelete = CASE WHEN p.can_delete = 0 THEN 0 ELSE 1 END,
       CanEditUrl = CASE WHEN p.can_edit_url = 0 THEN 0 ELSE 1 END, CanStyle = CASE WHEN p.can_style = 1 THEN 1 ELSE 0 END,
       CanScript = CASE WHEN p.can_script = 1 THEN 1 ELSE 0 END, CanHaveSubpages = CASE WHEN p.can_have_subpage = 0 THEN 0 ELSE 1 END,
       Embed = php_archive.nz(p.embed), Styles = php_archive.nz(p.styles), Scripts = php_archive.nz(p.scripts),
       ImageMediaId = CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('page_media', p.image)) THEN php_archive.gs('page_media', p.image) END,
       ImageAlt = LEFT(php_archive.nz(p.image_alt), 300),
       Image2MediaId = CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('page_media', p.image2)) THEN php_archive.gs('page_media', p.image2) END,
       Image2Alt = LEFT(php_archive.nz(p.image_alt2), 300),
       DisplayOrder = ISNULL(p.sort, 0), ActiveAtUtc = php_archive.unix(p.active_at), ExpireAtUtc = php_archive.unix(p.expire_at),
       UpdatedOnUtc = ISNULL(php_archive.utc(p.updated_at), @now)
FROM dbo.CMSPages c
JOIN #pg p ON p.flat_slug = c.Slug
WHERE c.Deleted = 0 AND p.id = (SELECT MIN(id) FROM #pg x WHERE x.flat_slug = p.flat_slug)
  AND (c.Id <> php_archive.g('content_pages', p.id) OR ISNULL(c.Body, N'') <> ISNULL(php_archive.nz(p.body), N'') OR c.Title <> LEFT(p.name, 300));

INSERT dbo.CMSPages (Id, Title, Slug, Body, Status, PageGroupId, DisplayOrder, IsSystemPage, Deleted, CreatedOnUtc, UpdatedOnUtc, ShowInFooter,
       ShowInTopBar, ActiveAtUtc, CanDelete, CanEdit, CanEditUrl, CanHaveSubpages, CanScript, CanStyle, CssClass, DisplayInSitemap, Embed,
       ExpireAtUtc, ExtraJson, Image2Alt, Image2MediaId, ImageAlt, ImageMediaId, MenuText, ParentId, Scripts, ShortDescription, Styles, TabsJson, Template)
SELECT php_archive.g('content_pages', p.id), LEFT(p.name, 300), p.flat_slug, php_archive.nz(p.body), CASE WHEN p.is_active = 1 THEN 1 ELSE 0 END,
       NULL, ISNULL(p.sort, 0), CASE WHEN p.can_delete = 0 THEN 1 ELSE 0 END, 0,
       ISNULL(php_archive.utc(p.created_at), @now), ISNULL(php_archive.utc(p.updated_at), @now), 0,
       CASE WHEN p.display_in_menu = 1 THEN 1 ELSE 0 END, php_archive.unix(p.active_at),
       CASE WHEN p.can_delete = 0 THEN 0 ELSE 1 END, CASE WHEN p.can_edit = 0 THEN 0 ELSE 1 END, CASE WHEN p.can_edit_url = 0 THEN 0 ELSE 1 END,
       CASE WHEN p.can_have_subpage = 0 THEN 0 ELSE 1 END, CASE WHEN p.can_script = 1 THEN 1 ELSE 0 END, CASE WHEN p.can_style = 1 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(p.class), 200), CASE WHEN p.display_in_sitemap = 0 THEN 0 ELSE 1 END, php_archive.nz(p.embed),
       php_archive.unix(p.expire_at), NULL, LEFT(php_archive.nz(p.image_alt2), 300),
       CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('page_media', p.image2)) THEN php_archive.gs('page_media', p.image2) END,
       LEFT(php_archive.nz(p.image_alt), 300),
       CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('page_media', p.image)) THEN php_archive.gs('page_media', p.image) END,
       LEFT(php_archive.nz(p.menu_text), 300), NULL, php_archive.nz(p.scripts), php_archive.nz(p.short), php_archive.nz(p.styles), NULL,
       LEFT(ISNULL(php_archive.nz(p.template), N'1column'), 50)
FROM #pg p
WHERE p.id = (SELECT MIN(id) FROM #pg x WHERE x.flat_slug = p.flat_slug)
  AND NOT EXISTS (SELECT 1 FROM dbo.CMSPages c WHERE c.Slug = p.flat_slug AND c.Deleted = 0);

IF OBJECT_ID(N'php_archive._map_page') IS NOT NULL DROP TABLE php_archive._map_page;
SELECT p.id AS php_id, c.Id AS net_id
INTO php_archive._map_page
FROM #pg p JOIN dbo.CMSPages c ON c.Slug = p.flat_slug AND c.Deleted = 0;

UPDATE c SET ParentId = mp.net_id
FROM dbo.CMSPages c
JOIN php_archive._map_page m ON m.net_id = c.Id
JOIN #pg p ON p.id = m.php_id
JOIN php_archive._map_page mp ON mp.php_id = p.parent_id
WHERE ISNULL(p.parent_id, 0) <> 0 AND (c.ParentId IS NULL OR c.ParentId <> mp.net_id);

-- Page SEO.
MERGE dbo.SeoMetadata AS t
USING (
    SELECT m.net_id, LEFT(php_archive.nz(p.meta_title), 300) AS mt, LEFT(php_archive.nz(p.meta_description), 500) AS md,
           LEFT(php_archive.nz(p.meta_keywords), 500) AS mk, LEFT(php_archive.nz(p.h1), 300) AS h1, LEFT(php_archive.nz(p.canonical_url), 500) AS cu,
           php_archive.nz(p.meta_open_graph) AS og, php_archive.nz(p.meta_custom_tags) AS ct, php_archive.nz(p.meta_footer_tags) AS ft
    FROM #pg p JOIN php_archive._map_page m ON m.php_id = p.id
    WHERE p.id = (SELECT MIN(id) FROM #pg x WHERE x.flat_slug = p.flat_slug)
) s ON t.EntityType = 4 AND t.EntityId = s.net_id
WHEN MATCHED THEN UPDATE SET MetaTitle = s.mt, MetaDescription = s.md, MetaKeywords = s.mk, H1 = s.h1, CanonicalUrl = s.cu,
                             MetaOpenGraph = s.og, MetaCustomTags = s.ct, MetaFooterTags = s.ft, UpdatedOnUtc = @now
WHEN NOT MATCHED AND COALESCE(s.mt, s.md, s.mk, s.h1, s.cu, s.og, s.ct, s.ft) IS NOT NULL THEN
    INSERT (Id, EntityType, EntityId, MetaTitle, MetaDescription, MetaKeywords, CanonicalUrl, H1, MetaOpenGraph, MetaCustomTags, MetaFooterTags, NoIndex, CreatedOnUtc, UpdatedOnUtc)
    VALUES (php_archive.gs('seo', CONCAT(4, ':', s.net_id)), 4, s.net_id, s.mt, s.md, s.mk, s.cu, s.h1, s.og, s.ct, s.ft, 0, @now, @now);

-- .NET seed pages that the PHP site does not have.
UPDATE dbo.CMSPages SET Status = 0, UpdatedOnUtc = @now
WHERE Slug IN (N'shipping-returns', N'privacy-policy', N'conditions-of-use', N'customer-service') AND Status = 1
  AND Id NOT IN (SELECT net_id FROM php_archive._map_page);

-- Drafts and backups.
INSERT dbo.CMSPageDrafts (Id, PageId, Name, DraftType, ContentJson, CreatedByName, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('content_pages_drafts', d.id), m.net_id, LEFT(ISNULL(php_archive.nz(d.name), N'Draft'), 300),
       LEFT(ISNULL(php_archive.nz(d.draft_type), N'draft'), 20),
       (SELECT LEFT(ISNULL(php_archive.nz(d.name), N''), 300) AS title, php_archive.nz(d.template) AS template, php_archive.nz(d.class) AS cssClass,
               php_archive.nz(d.short) AS shortDescription, php_archive.nz(d.body) AS body, php_archive.nz(d.image_alt) AS imageAlt,
               php_archive.nz(d.image_alt2) AS image2Alt, php_archive.nz(d.embed) AS embed, php_archive.nz(d.styles) AS styles,
               php_archive.nz(d.scripts) AS scripts, JSON_QUERY(N'[]') AS tabs, JSON_QUERY(N'{}') AS extra
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
       NULL, ISNULL(php_archive.utc(d.created_at), @now), ISNULL(php_archive.utc(d.updated_at), @now)
FROM php_archive.content_pages_drafts d
JOIN php_archive._map_page m ON m.php_id = d.page_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSPageDrafts x WHERE x.Id = php_archive.g('content_pages_drafts', d.id));

/* ---- Layout rows already imported by db-script 55: bring to live values ------------------------- */
UPDATE c SET Name = LEFT(b.name, 200), Body = php_archive.nz(b.body), ImageAlt = LEFT(php_archive.nz(b.image_alt), 300),
       IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END, UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.CMSContentBlocks c JOIN php_archive.content_blocks b ON b.alias = c.Alias
WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1
  AND (ISNULL(c.Body, N'') <> ISNULL(php_archive.nz(b.body), N'') OR c.Name <> LEFT(b.name, 200) OR c.IsActive <> CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END);

UPDATE c SET Caption = php_archive.nz(b.caption), Url = LEFT(php_archive.nz(b.url), 1000), UrlLabel = LEFT(php_archive.nz(b.url_label), 200),
       UrlTarget = LEFT(php_archive.nz(b.url_target), 20), CssClass = LEFT(php_archive.nz(b.class), 200), ImageAlt = LEFT(php_archive.nz(b.image_alt), 300),
       Image2Alt = LEFT(php_archive.nz(b.image_alt2), 300), VideoUrl = LEFT(php_archive.nz(b.video), 1000), Embed = php_archive.nz(b.embed),
       DisplayOrder = ISNULL(b.sort, 0), IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END,
       ActiveAtUtc = php_archive.utc(b.active_at), ExpireAtUtc = php_archive.utc(b.expire_at), UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.CMSMarketingPanels c JOIN php_archive.marketing_panels b ON b.name = c.Name
WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1;

UPDATE c SET Title = LEFT(php_archive.nz(b.title), 300), Body = php_archive.nz(b.body), Url = LEFT(php_archive.nz(b.url), 1000),
       UrlLabel = LEFT(php_archive.nz(b.url_label), 200), UrlTarget = LEFT(php_archive.nz(b.url_target), 20), CssClass = LEFT(php_archive.nz(b.class), 200),
       ImageAlt = LEFT(php_archive.nz(b.image_alt), 300), Image2Alt = LEFT(php_archive.nz(b.image_alt2), 300), Location = LEFT(php_archive.nz(b.location), 100),
       DisplayOrder = ISNULL(b.sort, 0), IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END,
       ActiveAtUtc = php_archive.utc(b.active_at), ExpireAtUtc = php_archive.utc(b.expire_at), UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.CMSCtas c JOIN php_archive.marketing_ctas b ON b.name = c.Name
WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1;

-- Entry slugs: PHP keeps the routed path ("media/heckler--koch-pistol-parts"); .NET routes /shop/media/{slug}, so
-- only the last segment is kept. A few live entries hold their external article URL in the slug (the link is the
-- url column anyway); those get the alias so the detail page still has a working slug.
UPDATE c SET Name = LEFT(b.name, 300),
       Slug = CASE WHEN php_archive.nz(b.slug) IS NULL THEN NULL
                   WHEN b.slug LIKE N'http://%' OR b.slug LIKE N'https://%' OR b.slug LIKE N'//%' THEN LEFT(php_archive.nz(b.alias), 300)
                   ELSE LEFT(RIGHT(RTRIM(b.slug), CHARINDEX(N'/', REVERSE(RTRIM(b.slug)) + N'/') - 1), 300) END,
       Subtitle = LEFT(php_archive.nz(b.subtitle), 500),
       Summary = php_archive.nz(b.summary), Body = php_archive.nz(b.body), Url = LEFT(php_archive.nz(b.url), 1000),
       UrlLabel = LEFT(php_archive.nz(b.url_label), 200), UrlTarget = LEFT(php_archive.nz(b.url_target), 20), ImageAlt = LEFT(php_archive.nz(b.image_alt), 300),
       Image2Alt = LEFT(php_archive.nz(b.image_alt2), 300), VideoUrl = LEFT(php_archive.nz(b.video), 1000),
       Alt1 = LEFT(php_archive.nz(b.alt1), 500), Alt2 = LEFT(php_archive.nz(b.alt2), 500), Alt3 = LEFT(php_archive.nz(b.alt3), 500), Alt4 = LEFT(php_archive.nz(b.alt4), 500),
       Tags = LEFT(php_archive.nz(b.tags), 1000), Date = php_archive.utc(b.date), Date2 = php_archive.utc(b.date2),
       H1Tag = LEFT(php_archive.nz(b.h1_tag), 300), SummaryHeading = LEFT(php_archive.nz(b.summary_heading), 300), BodyHeading = LEFT(php_archive.nz(b.body_heading), 300),
       IsFeatured = CASE WHEN b.is_featured = 1 THEN 1 ELSE 0 END, IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END, DisplayOrder = ISNULL(b.sort, 0),
       ActiveAtUtc = php_archive.utc(b.active_at), ExpireAtUtc = php_archive.utc(b.expire_at), UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.CMSComponentEntries c JOIN php_archive.components_entry b ON b.alias = c.Alias
WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1;

-- Component categories (PHP components_category): Details, Custom Class, image alt texts and the images when the
-- file was copied (storage/components). Matched by component alias + category name.
IF OBJECT_ID(N'tempdb..#cc') IS NOT NULL DROP TABLE #cc;
SELECT c.Id AS net_id, pc.*
INTO #cc
FROM dbo.CMSComponentCategories c
JOIN dbo.CMSComponents comp ON comp.Id = c.ComponentId
JOIN php_archive.components pcomp ON pcomp.alias = comp.Alias AND ISNULL(pcomp.store_id, 1) = 1
JOIN php_archive.components_category pc ON pc.component_id = pcomp.id AND pc.name = c.Name
WHERE c.Deleted = 0
  AND pc.id = (SELECT MIN(x.id) FROM php_archive.components_category x WHERE x.component_id = pc.component_id AND x.name = pc.name);

INSERT dbo.Media (Id, OriginalFileName, SeoFileName, AssetKey, MediaType, MimeType, FileSizeBytes, AltText, Title, Deleted, CreatedOnUtc, UpdatedOnUtc, Url)
SELECT php_archive.gs('component_category_media', f.name), f.name,
       LEFT(N'php-component-categories-' + CONVERT(nvarchar(20), ROW_NUMBER() OVER (ORDER BY f.name)) + N'-' + f.name, 400),
       N'php/components/' + f.name, 0, f.mime, f.size_bytes, NULL, NULL, 0, @now, @now, N'/uploads/php/components/' + f.name
FROM php_archive._files f
WHERE f.folder = N'components'
  AND EXISTS (SELECT 1 FROM #cc p WHERE p.image = f.name OR p.image2 = f.name)
  AND NOT EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('component_category_media', f.name));

UPDATE c SET Slug = CASE WHEN php_archive.nz(p.slug) IS NULL THEN c.Slug
                         ELSE LEFT(RIGHT(RTRIM(p.slug), CHARINDEX(N'/', REVERSE(RTRIM(p.slug)) + N'/') - 1), 200) END,
       Summary = php_archive.nz(p.summary), Body = php_archive.nz(p.body), CssClass = LEFT(php_archive.nz(p.class), 200),
       ImageAlt = LEFT(php_archive.nz(p.image_alt), 300), Image2Alt = LEFT(php_archive.nz(p.image_alt2), 300),
       ImageMediaId = CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('component_category_media', p.image))
                           THEN php_archive.gs('component_category_media', p.image) ELSE c.ImageMediaId END,
       Image2MediaId = CASE WHEN EXISTS (SELECT 1 FROM dbo.Media m WHERE m.Id = php_archive.gs('component_category_media', p.image2))
                            THEN php_archive.gs('component_category_media', p.image2) ELSE c.Image2MediaId END,
       DisplayOrder = ISNULL(p.sort, c.DisplayOrder), IsActive = CASE WHEN p.is_active = 0 THEN 0 ELSE 1 END,
       UpdatedOnUtc = ISNULL(php_archive.utc(p.updated_at), @now)
FROM dbo.CMSComponentCategories c JOIN #cc p ON p.net_id = c.Id;

-- Category SEO (SeoEntityType.ComponentCategory = 9) and entry SEO (ComponentEntry = 8) from the meta_* columns.
MERGE dbo.SeoMetadata AS t
USING (
    SELECT p.net_id, LEFT(php_archive.nz(p.meta_title), 300) AS mt, LEFT(php_archive.nz(p.meta_description), 500) AS md,
           LEFT(php_archive.nz(p.meta_keywords), 500) AS mk, php_archive.nz(p.meta_open_graph) AS og,
           php_archive.nz(p.meta_custom_tags) AS ct, php_archive.nz(p.meta_footer_tags) AS ft
    FROM #cc p
) s ON t.EntityType = 9 AND t.EntityId = s.net_id
WHEN MATCHED THEN UPDATE SET MetaTitle = s.mt, MetaDescription = s.md, MetaKeywords = s.mk,
                             MetaOpenGraph = s.og, MetaCustomTags = s.ct, MetaFooterTags = s.ft, UpdatedOnUtc = @now
WHEN NOT MATCHED AND COALESCE(s.mt, s.md, s.mk, s.og, s.ct, s.ft) IS NOT NULL THEN
    INSERT (Id, EntityType, EntityId, MetaTitle, MetaDescription, MetaKeywords, MetaOpenGraph, MetaCustomTags, MetaFooterTags, NoIndex, CreatedOnUtc, UpdatedOnUtc)
    VALUES (php_archive.gs('seo', CONCAT(9, ':', s.net_id)), 9, s.net_id, s.mt, s.md, s.mk, s.og, s.ct, s.ft, 0, @now, @now);

MERGE dbo.SeoMetadata AS t
USING (
    SELECT c.Id AS net_id, LEFT(php_archive.nz(b.meta_title), 300) AS mt, LEFT(php_archive.nz(b.meta_description), 500) AS md,
           LEFT(php_archive.nz(b.meta_keywords), 500) AS mk, php_archive.nz(b.meta_open_graph) AS og,
           php_archive.nz(b.meta_custom_tags) AS ct, php_archive.nz(b.meta_footer_tags) AS ft
    FROM dbo.CMSComponentEntries c JOIN php_archive.components_entry b ON b.alias = c.Alias
    WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1
      AND b.id = (SELECT MIN(x.id) FROM php_archive.components_entry x WHERE x.alias = b.alias AND ISNULL(x.store_id, 1) = 1)
) s ON t.EntityType = 8 AND t.EntityId = s.net_id
WHEN MATCHED THEN UPDATE SET MetaTitle = s.mt, MetaDescription = s.md, MetaKeywords = s.mk,
                             MetaOpenGraph = s.og, MetaCustomTags = s.ct, MetaFooterTags = s.ft, UpdatedOnUtc = @now
WHEN NOT MATCHED AND COALESCE(s.mt, s.md, s.mk, s.og, s.ct, s.ft) IS NOT NULL THEN
    INSERT (Id, EntityType, EntityId, MetaTitle, MetaDescription, MetaKeywords, MetaOpenGraph, MetaCustomTags, MetaFooterTags, NoIndex, CreatedOnUtc, UpdatedOnUtc)
    VALUES (php_archive.gs('seo', CONCAT(8, ':', s.net_id)), 8, s.net_id, s.mt, s.md, s.mk, s.og, s.ct, s.ft, 0, @now, @now);

UPDATE c SET Title = LEFT(php_archive.nz(b.title), 300), Summary = php_archive.nz(b.summary), Body = php_archive.nz(b.body), CssClass = LEFT(php_archive.nz(b.class), 200),
       Template = LEFT(php_archive.nz(b.template), 150), FeaturedOnly = CASE WHEN b.featured = 1 THEN 1 ELSE 0 END, ImageAlt = LEFT(php_archive.nz(b.image_alt), 300),
       Image2Alt = LEFT(php_archive.nz(b.image_alt2), 300), Embed = php_archive.nz(b.embed), Styles = php_archive.nz(b.styles), Scripts = php_archive.nz(b.scripts),
       OrderBy = LEFT(php_archive.nz(b.order_by), 20), OrderDescending = CASE WHEN b.order_direction = N'desc' THEN 1 ELSE 0 END,
       Limit = ISNULL(b.limit, 0), DisplayOrder = ISNULL(b.sort, 0), IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END,
       UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.CMSWidgets c JOIN php_archive.components_widget b ON b.name = c.Name
WHERE c.Deleted = 0 AND ISNULL(b.store_id, 1) = 1;

UPDATE c SET Body = php_archive.nz(b.body), Url = LEFT(php_archive.nz(b.url), 1000), Styles = php_archive.nz(b.styles), CssClass = LEFT(php_archive.nz(b.class), 200),
       IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END, EmailzSaveTo = LEFT(php_archive.nz(b.emailz_save_to), 50),
       EmailzListId = LEFT(php_archive.nz(b.emailz_list_id), 50), EmailzGroupId = LEFT(php_archive.nz(b.emailz_group_id), 50),
       Views = ISNULL(t.views, c.Views), Conversions = ISNULL(t.conversions, c.Conversions), UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.Overlays c JOIN php_archive.overlay b ON b.name = c.Name
OUTER APPLY (SELECT SUM(views) AS views, SUM(conversions) AS conversions FROM php_archive.overlay_tracking ot WHERE ot.overlay_id = b.id) t
WHERE c.Deleted = 0;

UPDATE c SET IsActive = CASE WHEN b.is_active = 0 THEN 0 ELSE 1 END, ActiveAtUtc = ISNULL(php_archive.utc(b.active_at), c.ActiveAtUtc),
       ExpireAtUtc = php_archive.utc(b.expire_at), CookieLifeDays = ISNULL(b.cookie_life, c.CookieLifeDays), DelaySeconds = ISNULL(b.delay_seconds, c.DelaySeconds),
       DelayPageViews = ISNULL(b.delay_page_views, c.DelayPageViews), UrlWhitelist = php_archive.nz(b.url_whitelist), UrlBlacklist = php_archive.nz(b.url_blacklist),
       UpdatedOnUtc = ISNULL(php_archive.utc(b.updated_at), @now)
FROM dbo.OverlayCampaigns c JOIN php_archive.overlay_campaigns b ON b.name = c.Name
WHERE c.Deleted = 0;

/* ---- Entry links ------------------------------------------------------------------------------- */
INSERT dbo.CMSComponentEntryProducts (Id, EntryId, ProductId, DisplayOrder)
SELECT php_archive.g('components_relations', r.id), e.Id, php_archive.g('ecomm_product', r.item_id), ISNULL(r.sort, 0)
FROM php_archive.components_relations r
JOIN php_archive.components_entry pe ON pe.id = r.entry_id
JOIN dbo.CMSComponentEntries e ON e.Alias = pe.alias AND e.Deleted = 0
WHERE r.item_type = N'ecomm_product'
  AND EXISTS (SELECT 1 FROM dbo.Products p WHERE p.Id = php_archive.g('ecomm_product', r.item_id))
  AND NOT EXISTS (SELECT 1 FROM dbo.CMSComponentEntryProducts x WHERE x.EntryId = e.Id AND x.ProductId = php_archive.g('ecomm_product', r.item_id));

INSERT dbo.CMSComponentEntryComponentCategories (Id, EntryId, CategoryId)
SELECT php_archive.g('components_relations', r.id), e.Id, cc.Id
FROM php_archive.components_relations r
JOIN php_archive.components_entry pe ON pe.id = r.entry_id
JOIN dbo.CMSComponentEntries e ON e.Alias = pe.alias AND e.Deleted = 0
JOIN php_archive.components_category pc ON pc.id = r.item_id
JOIN dbo.CMSComponentCategories cc ON cc.Name = pc.name AND cc.Deleted = 0
WHERE r.item_type = N'category'
  AND NOT EXISTS (SELECT 1 FROM dbo.CMSComponentEntryComponentCategories x WHERE x.EntryId = e.Id AND x.CategoryId = cc.Id);

/* ---- /storage/ links -> /uploads/php/ ---------------------------------------------------------- */
DECLARE @t TABLE (tbl sysname, col sysname);
INSERT @t VALUES (N'CMSPages', N'Body'), (N'CMSPages', N'ShortDescription'), (N'CMSPageDrafts', N'ContentJson'), (N'CMSContentBlocks', N'Body'),
    (N'CMSComponentEntries', N'Body'), (N'CMSComponentEntries', N'Summary'), (N'CMSMarketingPanels', N'Caption'), (N'CMSCtas', N'Body'),
    (N'CMSWidgets', N'Body'), (N'Overlays', N'Body'), (N'Products', N'FullDescription'), (N'Products', N'ShortDescription'),
    (N'Categories', N'Description'), (N'Manufacturers', N'Description'), (N'EmailTemplates', N'HtmlBody');
DECLARE @rewrite nvarchar(max) = (
    SELECT STRING_AGG(CONVERT(nvarchar(max),
        N'UPDATE dbo.' + QUOTENAME(tbl) + N' SET ' + QUOTENAME(col) + N' = REPLACE(REPLACE(REPLACE(' + QUOTENAME(col)
        + N', N''https://hkpartspro.com/storage/'', N''/uploads/php/''), N''http://hkpartspro.com/storage/'', N''/uploads/php/''), N''/storage/'', N''/uploads/php/'')'
        + N' WHERE ' + QUOTENAME(col) + N' LIKE N''%/storage/%'';'), NCHAR(10))
    FROM @t);
EXEC sp_executesql @rewrite;

/* ---- Renamed slugs -> UrlRedirects ------------------------------------------------------------- */
-- PHP kept every old slug of a product/category/page in `slug` and still served the item there. Where the
-- .NET slug differs (product renamed, or a nested page URL flattened: contact-us/thank-you -> thank-you),
-- add a 301 so the old URL keeps working. Runs here because pages only exist after this module.
IF OBJECT_ID(N'tempdb..#rs') IS NOT NULL DROP TABLE #rs;
SELECT s.id, s.slug, N'/shop/product/' + np.Slug AS target
INTO #rs
FROM php_archive.slug s JOIN dbo.Products np ON np.Id = php_archive.g('ecomm_product', s.item_id)
WHERE s.type = N'product' AND np.Slug IS NOT NULL AND np.Slug <> s.slug
UNION ALL
SELECT s.id, s.slug, N'/shop/category/' + nc.Slug
FROM php_archive.slug s JOIN dbo.Categories nc ON nc.Id = php_archive.g('ecomm_category', s.item_id)
WHERE s.type = N'category' AND nc.Slug IS NOT NULL AND nc.Slug <> s.slug
UNION ALL
SELECT s.id, s.slug, N'/shop/page/' + c.Slug
FROM php_archive.slug s JOIN php_archive._map_page m ON m.php_id = s.item_id JOIN dbo.CMSPages c ON c.Id = m.net_id AND c.Deleted = 0
WHERE s.type = N'page' AND c.Slug <> s.slug;

INSERT dbo.UrlRedirects (Id, SourcePath, TargetUrl, StatusCode, IsAutoGenerated, IsActive, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('slug', r.id), LEFT(r.slug, 450), LEFT(r.target, 2000), 301, 1, 1, @now, @now
FROM #rs r
WHERE r.id = (SELECT MIN(x.id) FROM #rs x WHERE x.slug = r.slug)
  AND NOT EXISTS (SELECT 1 FROM dbo.UrlRedirects u WHERE u.SourcePath = LEFT(r.slug, 450) OR u.Id = php_archive.g('slug', r.id));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(DISTINCT slug) FROM #rs; SELECT @b = COUNT(*) FROM dbo.UrlRedirects u WHERE u.IsActive = 1 AND u.SourcePath IN (SELECT LEFT(slug, 450) FROM #rs);
EXEC php_archive.check_add 'M09', N'Redirects for renamed PHP slugs', @a, @b, N'Old product/page URLs PHP still served now redirect (new 301, or an existing PHP redirect)';
SELECT @a = COUNT(DISTINCT flat_slug) FROM #pg; SELECT @b = COUNT(*) FROM php_archive._map_page m WHERE m.php_id = (SELECT MIN(id) FROM #pg x WHERE x.flat_slug = (SELECT flat_slug FROM #pg y WHERE y.id = m.php_id));
EXEC php_archive.check_add 'M09', N'CMS pages (store 1)', @a, @b, N'Store 2 home page kept in php_archive; 4 .NET-only seed pages set to Draft';
SELECT @a = COUNT(*) FROM #pg p JOIN #pg q ON q.id = p.parent_id; SELECT @b = COUNT(*) FROM dbo.CMSPages WHERE ParentId IS NOT NULL AND Id IN (SELECT net_id FROM php_archive._map_page);
EXEC php_archive.check_add 'M09', N'Sub-pages linked to parent', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.content_pages_drafts; SELECT @b = COUNT(*) FROM dbo.CMSPageDrafts WHERE Id IN (SELECT php_archive.g('content_pages_drafts', id) FROM php_archive.content_pages_drafts);
EXEC php_archive.check_add 'M09', N'Page drafts / backups', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.content_blocks; SELECT @b = COUNT(*) FROM dbo.CMSContentBlocks c JOIN php_archive.content_blocks b ON b.alias = c.Alias AND ISNULL(c.Body, N'') = REPLACE(ISNULL(php_archive.nz(b.body), N''), N'/storage/', N'/uploads/php/');
EXEC php_archive.check_add 'M09', N'Content blocks equal to live', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.marketing_panels; SELECT @b = COUNT(*) FROM dbo.CMSMarketingPanels c WHERE EXISTS (SELECT 1 FROM php_archive.marketing_panels b WHERE b.name = c.Name);
EXEC php_archive.check_add 'M09', N'Marketing panels', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.marketing_ctas; SELECT @b = COUNT(*) FROM dbo.CMSCtas c WHERE EXISTS (SELECT 1 FROM php_archive.marketing_ctas b WHERE b.name = c.Name);
EXEC php_archive.check_add 'M09', N'CTAs', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.components_entry; SELECT @b = COUNT(*) FROM dbo.CMSComponentEntries c WHERE EXISTS (SELECT 1 FROM php_archive.components_entry b WHERE b.alias = c.Alias);
EXEC php_archive.check_add 'M09', N'Component entries', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.components_category c WHERE EXISTS (SELECT 1 FROM php_archive.components x WHERE x.id = c.component_id);
SELECT @b = COUNT(*) FROM dbo.CMSComponentCategories c WHERE EXISTS (SELECT 1 FROM php_archive.components_category b WHERE b.name = c.Name);
EXEC php_archive.check_add 'M09', N'Component categories (live components)', @a, @b, N'7 test categories of deleted components 8/9 kept in php_archive';
SELECT @a = COUNT(*) FROM php_archive.components_widget; SELECT @b = COUNT(*) FROM dbo.CMSWidgets c WHERE EXISTS (SELECT 1 FROM php_archive.components_widget b WHERE b.name = c.Name);
EXEC php_archive.check_add 'M09', N'Widgets', @a, @b;
SELECT @a = (SELECT COUNT(*) FROM php_archive.overlay) + (SELECT COUNT(*) FROM php_archive.overlay_campaigns);
SELECT @b = (SELECT COUNT(*) FROM dbo.Overlays c WHERE EXISTS (SELECT 1 FROM php_archive.overlay b WHERE b.name = c.Name))
          + (SELECT COUNT(*) FROM dbo.OverlayCampaigns c WHERE EXISTS (SELECT 1 FROM php_archive.overlay_campaigns b WHERE b.name = c.Name));
EXEC php_archive.check_add 'M09', N'Overlays + campaigns', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.components_relations r WHERE r.item_type = N'category' OR EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.item_id);
SELECT @b = (SELECT COUNT(*) FROM dbo.CMSComponentEntryProducts) + (SELECT COUNT(*) FROM dbo.CMSComponentEntryComponentCategories);
EXEC php_archive.check_add 'M09', N'Entry links', @a, @b, N'All 16 entry-product links point to products deleted in PHP';

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M09' ORDER BY item;
GO
