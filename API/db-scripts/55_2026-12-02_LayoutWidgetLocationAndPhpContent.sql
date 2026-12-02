/* =====================================================================================
 Layout (PHP parity, part 2) — migrations 20261202094808_AddCmsWidgetPageLocation and
 20261202095301_ImportPhpLayoutContent.
 GENERATED with `dotnet ef migrations script --idempotent` (a GO was added between the two migrations so
 the data batch compiles against the new column). Do not hand-edit — regenerate. Safe to re-run.

 New column : CMSWidgetPages.Location (PHP components_widget_pages.location; default after_content)
 Data import: PHP content_blocks, marketing_panels, marketing_ctas(+pages), components_category/entry,
              components_widget(+pages), overlay_campaigns, overlay → CMS* / Overlay* tables, a
              "home-page" system CMS page, and 18 Media rows under /uploads/php-layout/.
              Every row is skipped when already present. The five seeded components' field sets are
              corrected to the PHP ones.
 Images     : API/src/API/SeedAssets/php-layout → copied to the local uploads root at API startup.
              With Azure storage, upload that folder to the container under php-layout/ instead.
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202094808_AddCmsWidgetPageLocation'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [Location] nvarchar(50) NOT NULL DEFAULT N'after_content';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202094808_AddCmsWidgetPageLocation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202094808_AddCmsWidgetPageLocation', N'9.0.0');
END;

GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095301_ImportPhpLayoutContent'
)
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '327019e0-a390-46dc-ae97-129ea2fce675')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('327019e0-a390-46dc-ae97-129ea2fce675', N'heckler-koch-logo.png', N'php-layout-wysiwyg-heckler-koch-logo', N'php-layout/wysiwyg/heckler-koch-logo.png', N'/uploads/php-layout/wysiwyg/heckler-koch-logo.png', 0, N'image/png', 2797, N'heckler-koch-logo', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '7525b744-f4ab-46a7-a445-8138e269e353')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('7525b744-f4ab-46a7-a445-8138e269e353', N'sp5k-pdw-left-web.jpg', N'php-layout-panels-sp5k-pdw-left-web', N'php-layout/panels/sp5k-pdw-left-web.jpg', N'/uploads/php-layout/panels/sp5k-pdw-left-web.jpg', 0, N'image/jpeg', 23634, N'sp5k-pdw-left-web', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '330d541c-d301-4780-a243-d2bcfc12630e')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('330d541c-d301-4780-a243-d2bcfc12630e', N'sp5-1800x1600_r-1.jpg', N'php-layout-panels-sp5-1800x1600-r-1', N'php-layout/panels/sp5-1800x1600_r-1.jpg', N'/uploads/php-layout/panels/sp5-1800x1600_r-1.jpg', 0, N'image/jpeg', 262651, N'sp5-1800x1600_r-1', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '942c82d4-3d9e-45cc-aebc-37d3ff5eecab')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('942c82d4-3d9e-45cc-aebc-37d3ff5eecab', N'81000584-web.jpg', N'php-layout-panels-81000584-web', N'php-layout/panels/81000584-web.jpg', N'/uploads/php-layout/panels/81000584-web.jpg', 0, N'image/jpeg', 81981, N'81000584-web', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '5415be64-1f57-4619-a62f-876157b4988d')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('5415be64-1f57-4619-a62f-876157b4988d', N'mr556a1-fde-left-ctr_web.jpg', N'php-layout-panels-mr556a1-fde-left-ctr-web', N'php-layout/panels/mr556a1-fde-left-ctr_web.jpg', N'/uploads/php-layout/panels/mr556a1-fde-left-ctr_web.jpg', 0, N'image/jpeg', 114185, N'mr556a1-fde-left-ctr_web', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '27c66cb3-af38-40e6-a1b0-cfdac62d0984')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('27c66cb3-af38-40e6-a1b0-cfdac62d0984', N'mr672-lrp-right-2021.jpg', N'php-layout-panels-mr672-lrp-right-2021', N'php-layout/panels/mr672-lrp-right-2021.jpg', N'/uploads/php-layout/panels/mr672-lrp-right-2021.jpg', 0, N'image/jpeg', 138408, N'mr672-lrp-right-2021', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'dfc1fdb6-7e8c-4550-a68a-671bba696f28')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('dfc1fdb6-7e8c-4550-a68a-671bba696f28', N'sp5-1800x1600_r-1_1.jpg', N'php-layout-panels-sp5-1800x1600-r-1-1', N'php-layout/panels/sp5-1800x1600_r-1_1.jpg', N'/uploads/php-layout/panels/sp5-1800x1600_r-1_1.jpg', 0, N'image/jpeg', 262651, N'sp5-1800x1600_r-1_1', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '592064e8-952e-4383-ad58-61ccf1d609da')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('592064e8-952e-4383-ad58-61ccf1d609da', N'panel2.jpg', N'php-layout-panels-panel2', N'php-layout/panels/panel2.jpg', N'/uploads/php-layout/panels/panel2.jpg', 0, N'image/jpeg', 12327, N'panel2', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '46b5418a-54d3-4664-a6ad-645bb076c8e2')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('46b5418a-54d3-4664-a6ad-645bb076c8e2', N'panel1.jpg', N'php-layout-panels-panel1', N'php-layout/panels/panel1.jpg', N'/uploads/php-layout/panels/panel1.jpg', 0, N'image/jpeg', 12312, N'panel1', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'e4bfac21-c5f8-4eaa-a0ee-150858dbbaaf')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('e4bfac21-c5f8-4eaa-a0ee-150858dbbaaf', N'hk-parts-pro.jpg', N'php-layout-panels-hk-parts-pro', N'php-layout/panels/hk-parts-pro.jpg', N'/uploads/php-layout/panels/hk-parts-pro.jpg', 0, N'image/jpeg', 227923, N'hk-parts-pro', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '04b16a95-508f-4650-a663-1ae32716616e')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('04b16a95-508f-4650-a663-1ae32716616e', N'hk1.jpg', N'php-layout-panels-hk1', N'php-layout/panels/hk1.jpg', N'/uploads/php-layout/panels/hk1.jpg', 0, N'image/jpeg', 592465, N'hk1', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '293c4210-bcd2-4340-ac62-28a31b63d4ff')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('293c4210-bcd2-4340-ac62-28a31b63d4ff', N'military-guns-convertimage.jpg', N'php-layout-ctas-military-guns-convertimage', N'php-layout/ctas/military-guns-convertimage.jpg', N'/uploads/php-layout/ctas/military-guns-convertimage.jpg', 0, N'image/jpeg', 430442, N'military-guns-convertimage', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'f27f4125-5751-488e-a1dc-89f41b5f8e6d')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('f27f4125-5751-488e-a1dc-89f41b5f8e6d', N'bigstock-close-up-portrait-of-army-spec-386627227.jpg', N'php-layout-ctas-bigstock-close-up-portrait-of-army-spec-386627227', N'php-layout/ctas/bigstock-close-up-portrait-of-army-spec-386627227.jpg', N'/uploads/php-layout/ctas/bigstock-close-up-portrait-of-army-spec-386627227.jpg', 0, N'image/jpeg', 233722, N'bigstock-close-up-portrait-of-army-spec-386627227', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'ab8bc035-4967-4d91-a16f-7ed8e8f2dd29')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('ab8bc035-4967-4d91-a16f-7ed8e8f2dd29', N'vp9-2020-web-1.jpg', N'php-layout-components-vp9-2020-web-1', N'php-layout/components/vp9-2020-web-1.jpg', N'/uploads/php-layout/components/vp9-2020-web-1.jpg', 0, N'image/jpeg', 97013, N'vp9-2020-web-1', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '1bf07eb0-6308-49c8-a4db-63ad04aee967')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('1bf07eb0-6308-49c8-a4db-63ad04aee967', N'maxresdefault.jpg', N'php-layout-components-maxresdefault', N'php-layout/components/maxresdefault.jpg', N'/uploads/php-layout/components/maxresdefault.jpg', 0, N'image/jpeg', 404261, N'maxresdefault', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'c65a9528-2b2a-480b-a126-4bff03b30e6f')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('c65a9528-2b2a-480b-a126-4bff03b30e6f', N'eye_and_ear_protection_at_the_gun_range.jpeg', N'php-layout-components-eye-and-ear-protection-at-the-gun-range', N'php-layout/components/eye_and_ear_protection_at_the_gun_range.jpeg', N'/uploads/php-layout/components/eye_and_ear_protection_at_the_gun_range.jpeg', 0, N'image/jpeg', 63877, N'eye_and_ear_protection_at_the_gun_range', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = 'e82bde51-3416-4a47-a169-2c3e7659d2f0')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('e82bde51-3416-4a47-a169-2c3e7659d2f0', N'military-guns-convertimage.jpg', N'php-layout-components-military-guns-convertimage', N'php-layout/components/military-guns-convertimage.jpg', N'/uploads/php-layout/components/military-guns-convertimage.jpg', 0, N'image/jpeg', 430442, N'military-guns-convertimage', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [Media] WHERE [Id] = '1ecc7e5d-747d-4ae2-a0c4-cf838722ea18')
    INSERT INTO [Media] ([Id],[OriginalFileName],[SeoFileName],[AssetKey],[Url],[MediaType],[MimeType],[FileSizeBytes],[Title],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('1ecc7e5d-747d-4ae2-a0c4-cf838722ea18', N'hk-parts-accessories.jpg', N'php-layout-components-hk-parts-accessories', N'php-layout/components/hk-parts-accessories.jpg', N'/uploads/php-layout/components/hk-parts-accessories.jpg', 0, N'image/jpeg', 497550, N'hk-parts-accessories', 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0)
    INSERT INTO [CMSPages] ([Id],[Title],[Slug],[Body],[Status],[PageGroupId],[DisplayOrder],[ShowInTopBar],[ShowInFooter],[IsSystemPage],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('82c0e65a-041d-4f2c-ac0b-c4d8b4f9dd02', N'Home Page', N'home-page', NULL, 1, NULL, 0, 0, 0, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'customer-resources' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('7e2dea48-aefe-4d38-a014-7aeae5679eb2', N'Customer Resources', N'customer-resources', N'<ul class="theme-features-list list-unstyled">
                           
                            <li><a href="/customer/dashboard">My Account</a></li>
                            <li><a href="/privacy--terms">Privacy & Terms</a></li>
                        </ul>', NULL, NULL, 1, 0, '2014-10-28T17:46:19', '2020-05-19T15:38:41');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'footer-tagline' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('4122f427-6e19-4148-a866-413bb452a54e', N'Footer Tagline', N'footer-tagline', N'<p><em>Blue Ridge Supplies&nbsp;is a preferred distributor of Heckler & Koch pistols, rifles and firearm accessories. We are dedicated to providing a fast, efficient and secure customer experience.</em></p>
    <figure style="text-align: center;"><img src="/uploads/php-layout/wysiwyg/heckler-koch-logo.png" data-image="1" width="100" height="64" style="width: 100px; height: 64px;"></figure>', NULL, NULL, 1, 0, '2020-03-26T14:04:57', '2021-04-22T10:07:47');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'company-phone' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('654b6377-cf82-47f1-a502-617717e96e66', N'Company Phone', N'company-phone', N'<p>Number: 610-730-6313<br>Mon-Fri 9am to 7pm EST<br><br></p>', NULL, NULL, 1, 0, '2020-05-19T15:34:47', '2024-01-12T10:09:56');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'company-email' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('149bd239-b856-418c-af4c-6e93d290ea62', N'Company Email', N'company-email', N'<p>blueridgesupplies@rcn.com</p>', NULL, NULL, 1, 0, '2020-05-19T15:35:55', '2024-01-12T10:07:30');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'non-ffl-shipping-text' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('572a7d4f-384f-405c-a6cb-b05fdbac4227', N'Non FFL Shipping Text', N'non-ffl-shipping-text', N'<p>Non-FFL items from your order may be shipped directly to your home. Please provide your personal shipping address to directly receive any items that do not require transfer through a licensed dealer.</p>', NULL, NULL, 1, 0, '2020-05-21T18:37:12', '2020-05-21T18:37:12');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'ffl-shipping-text' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('96660344-eb13-4209-add8-73073350f8bf', N'FFL Shipping Text', N'ffl-shipping-text', N'<p>Firearms must be shipped to a licensed dealer. Please use the lookup tool below to select your preferred FFL dealer or a dealer near you. BRS will contact your selected dealer to initiate the transfer of your purchased firearms. Your dealer will contact you to pick up your firearms once they have been delivered.</p>', NULL, NULL, 1, 0, '2020-05-21T18:38:04', '2026-05-01T10:25:07');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'footer-links' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('a3422adb-bb37-45e1-a082-5bdeac9877d3', N'Footer Links', N'footer-links', N'<ul class="theme-features-list list-unstyled">
                            <li><a href="/hk-parts">Products</a></li><li><a href="/about-us">About Us</a></li><li><a href="/contact-us">Contact Us</a></li><li><a href="/shipping">Shipping</a></li><li><a href="/faq">FAQs</a></li><li><a href="/privacy--terms"><strong>Policies, Privacy & Terms & Conditions<br><br><br><br></strong><br><br></a></li>
                        </ul>', NULL, NULL, 1, 0, '2020-05-27T15:33:41', '2026-01-14T23:25:40');

    IF NOT EXISTS (SELECT 1 FROM [CMSContentBlocks] WHERE [Alias] = N'review-confirmation' AND [Deleted] = 0)
    INSERT INTO [CMSContentBlocks] ([Id],[Name],[Alias],[Body],[ImageMediaId],[ImageAlt],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('84a3c181-2417-4630-a65d-ae8c20143087', N'Review Confirmation', N'review-confirmation', N'<p style="text-align: center;">Thank you for submitting a review and please allow some time for your review to be approved before it is posted.<br></p>', NULL, NULL, 1, 0, '2020-07-17T11:43:11', '2021-02-18T13:17:38');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = 'ada31382-a11f-498c-a5fe-3ce3ee2e0651')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('ada31382-a11f-498c-a5fe-3ce3ee2e0651', N'Heckler & Koch Pistols', N'fade', N'<h2>Heckler & Koch Guns, Parts & Accessories</h2>
    <p>Shop Now for In-Stock Pistols</p>', N'/hand-guns', N'Shop Now', N'_self', '7525b744-f4ab-46a7-a445-8138e269e353', N'SP5K-PDW', '330d541c-d301-4780-a243-d2bcfc12630e', N'SP5', NULL, NULL, NULL, '2020-07-23T11:24:00', NULL, 6, 0, 0, '2020-07-23T11:24:41', '2022-02-14T11:04:39');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = 'f8e120e1-0010-4e07-ac7d-c68058fde302')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('f8e120e1-0010-4e07-ac7d-c68058fde302', N'Military Weapons', NULL, N'<h2>Parts by Heckler & Koch</h2>
    <p>Shop Our Variety of Gun Parts</p>', N'/hk-parts', N'Shop Now', N'_self', '942c82d4-3d9e-45cc-aebc-37d3ff5eecab', NULL, NULL, NULL, NULL, NULL, NULL, '2021-02-23T14:15:00', NULL, 7, 0, 0, '2021-02-23T14:16:19', '2022-02-14T11:04:42');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = 'bc5efd4d-d9ab-4ed3-a7fb-0475f44ce983')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('bc5efd4d-d9ab-4ed3-a7fb-0475f44ce983', N'Heckler & Koch Rifles', NULL, N'<h2>Heckler & Koch Rifles</h2>
    <p>Shop Now for In-Stock MR556 & MR762 Rifles</p>', N'/long-guns', N'Shop Now', N'_self', '5415be64-1f57-4619-a62f-876157b4988d', NULL, '27c66cb3-af38-40e6-a1b0-cfdac62d0984', NULL, NULL, NULL, NULL, '2021-04-15T17:46:00', NULL, 8, 0, 0, '2021-04-15T17:48:53', '2022-02-14T11:04:45');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = 'b2747d0a-d53e-4097-ac8c-d045c911fe9c')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('b2747d0a-d53e-4097-ac8c-d045c911fe9c', N'SP5', N'fade', N'<p><span style="font-size: 11px;"><span style="font-size: 18px;"><span style="font-size: 24px;">SP5, 9mm, two 30rd magazines, bungee sling and sight tool included</span></span></span></p>', N'/hk-sp5-9mm-two-30rd-magazines-bungee-sling-and-sight-tool-included', N'Shop Now', N'_self', 'dfc1fdb6-7e8c-4550-a68a-671bba696f28', N'SP5', NULL, N'HK VP9  + 2rd Conversion kit', NULL, NULL, NULL, '2021-05-06T19:25:00', NULL, 5, 0, 0, '2021-05-06T19:39:17', '2022-02-14T11:04:35');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = '005280c7-54b6-4a45-acef-232ec5bc1c31')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('005280c7-54b6-4a45-acef-232ec5bc1c31', N'HK MP5 30rd mags black  SALE $74.99 each', N'fade', N'<p><span style="font-size: 24px;">HK MP5 30rd mags black SALE $74.99 each&nbsp;</span></p>', N'/sp5-and-sp5k-30rd-magazine', N'Shop Now', N'_self', '592064e8-952e-4383-ad58-61ccf1d609da', NULL, NULL, NULL, NULL, NULL, NULL, '2022-02-05T09:19:00', '2022-03-31T00:00:00', 3, 0, 0, '2021-05-13T09:22:32', '2022-02-14T11:04:10');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = '7f3954f1-caf2-4f6a-aa21-d6221814cfd9')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('7f3954f1-caf2-4f6a-aa21-d6221814cfd9', N'HK MP5 30rd mags Ral8000 SALE $89.99 each', N'fade', N'<p><span style="font-size: 24px;">HK MP5 30rd mags RAL8000 SALE $89.99 each&nbsp;</span></p>', N'/mp5-30rd-magazine-ral8000', N'Shop Now', N'_self', '46b5418a-54d3-4664-a6ad-645bb076c8e2', NULL, NULL, NULL, NULL, NULL, NULL, '2022-02-05T00:00:00', '2022-03-31T00:00:00', 4, 0, 0, '2021-05-13T09:25:21', '2022-02-14T11:04:22');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = '62e283d8-a164-431a-a1d9-8398f6e4b441')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('62e283d8-a164-431a-a1d9-8398f6e4b441', N'Authorized Premium Dealer', NULL, N'<h3>Authorized Premium Dealer</h3>
    <p>of Heckler & Koch firearms, parts & accessories</p>', N'/all-products', N'Shop Now', N'_self', 'e4bfac21-c5f8-4eaa-a0ee-150858dbbaaf', NULL, NULL, NULL, NULL, NULL, NULL, '2022-02-14T11:05:00', NULL, 1, 1, 0, '2022-02-14T11:05:35', '2022-02-14T15:27:27');

    IF NOT EXISTS (SELECT 1 FROM [CMSMarketingPanels] WHERE [Id] = 'f8eb01dc-2552-45ca-a282-9dc2cee1e31f')
    INSERT INTO [CMSMarketingPanels] ([Id],[Name],[CssClass],[Caption],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[VideoUrl],[Embed],[UploadMediaId],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('f8eb01dc-2552-45ca-a282-9dc2cee1e31f', N'Authorized Premium Dealer', NULL, N'<h3>Authorized Premium Dealer</h3>
    <p>of Heckler & Koch firearms, parts & accessories</p>', N'/all-products', N'Shop Now', N'_self', '04b16a95-508f-4650-a663-1ae32716616e', NULL, NULL, NULL, NULL, NULL, NULL, '2022-02-14T11:05:00', NULL, 2, 1, 0, '2022-02-14T11:05:55', '2022-02-14T15:27:37');

    IF NOT EXISTS (SELECT 1 FROM [CMSCtas] WHERE [Id] = 'a1c11d85-9b79-4079-a9c0-e361fffdb9d4')
    INSERT INTO [CMSCtas] ([Id],[Name],[Title],[Body],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[CssClass],[Location],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('a1c11d85-9b79-4079-a9c0-e361fffdb9d4', N'Contact Us', NULL, NULL, N'/contact-us', NULL, N'_self', '293c4210-bcd2-4340-ac62-28a31b63d4ff', NULL, NULL, NULL, NULL, N'product_left', '2020-08-10T17:15:00', NULL, 0, 1, 0, '2020-08-10T17:16:44', '2021-02-24T17:30:08');

    IF NOT EXISTS (SELECT 1 FROM [CMSCtas] WHERE [Id] = 'dfc97604-9507-419c-a8cb-3531ce99fc97')
    INSERT INTO [CMSCtas] ([Id],[Name],[Title],[Body],[Url],[UrlLabel],[UrlTarget],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[CssClass],[Location],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('dfc97604-9507-419c-a8cb-3531ce99fc97', N'Media Center', NULL, NULL, N'/media-center', NULL, N'_self', 'f27f4125-5751-488e-a1dc-89f41b5f8e6d', NULL, NULL, NULL, N'fas fa-plus', N'product_left', '2021-02-24T17:21:00', NULL, 1, 1, 0, '2021-02-24T17:24:53', '2021-02-25T09:30:25');

    IF NOT EXISTS (SELECT 1 FROM [CMSCtaPages] WHERE [Id] = 'fa68d261-f2f8-4fd4-a5cc-e1a58f3ecd79') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSCtaPages] WHERE [CtaId] = 'dfc97604-9507-419c-a8cb-3531ce99fc97' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0))
    INSERT INTO [CMSCtaPages] ([Id],[CtaId],[PageId],[DisplayOrder]) VALUES ('fa68d261-f2f8-4fd4-a5cc-e1a58f3ecd79', 'dfc97604-9507-419c-a8cb-3531ce99fc97', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0), 0);

    IF NOT EXISTS (SELECT 1 FROM [CMSCtaPages] WHERE [Id] = 'dbd07012-1fb9-4fe8-a999-0bcbebc85f74') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSCtaPages] WHERE [CtaId] = 'a1c11d85-9b79-4079-a9c0-e361fffdb9d4' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0))
    INSERT INTO [CMSCtaPages] ([Id],[CtaId],[PageId],[DisplayOrder]) VALUES ('dbd07012-1fb9-4fe8-a999-0bcbebc85f74', 'a1c11d85-9b79-4079-a9c0-e361fffdb9d4', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'about-us' AND [Deleted] = 0), 0);

    UPDATE [CMSComponents] SET [FieldsJson] = N'[{"key":"slug","enabled":true,"label":"URL slug"},{"key":"date","enabled":true,"label":"Post Date"},{"key":"category","enabled":true,"label":"Category"},{"key":"video","enabled":true,"label":"Video"},{"key":"image","enabled":true,"label":"Listing Image"},{"key":"url","enabled":true,"label":"External URL Link"},{"key":"summary","enabled":true,"label":"Listing Summary"},{"key":"body","enabled":true,"label":"Article Details"},{"key":"document","enabled":true,"label":"Document Download"},{"key":"products","enabled":true,"label":"Products"}]', [NameLabel] = N'Title', [OrderBy] = N'date', [OrderDescending] = 1, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'media' AND [Deleted] = 0;

    UPDATE [CMSComponents] SET [FieldsJson] = N'[{"key":"summary","enabled":true,"label":"Summary"},{"key":"alt1","enabled":true,"label":"Icon Class","help":"Font Awesome class, e.g. fa-truck"}]', [NameLabel] = N'Feature', [OrderBy] = N'sort', [OrderDescending] = 0, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'features' AND [Deleted] = 0;

    UPDATE [CMSComponents] SET [FieldsJson] = N'[{"key":"body","enabled":true,"label":"Testimonial"},{"key":"featured","enabled":true,"label":"Featured"}]', [NameLabel] = N'Author', [OrderBy] = N'sort', [OrderDescending] = 0, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'testimonials' AND [Deleted] = 0;

    UPDATE [CMSComponents] SET [FieldsJson] = N'[{"key":"subtitle","enabled":true,"label":"Block Title"},{"key":"pages","enabled":true,"label":"Pages"},{"key":"products","enabled":true,"label":"Products"}]', [NameLabel] = N'Block name', [OrderBy] = N'sort', [OrderDescending] = 0, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'product-blocks' AND [Deleted] = 0;

    UPDATE [CMSComponents] SET [FieldsJson] = N'[{"key":"image","enabled":true,"label":"Icon / Logo"},{"key":"image2","enabled":true,"label":"Background Image"},{"key":"summary","enabled":true,"label":"Summary"},{"key":"url","enabled":true,"label":"Link URL"},{"key":"productCategories","enabled":true,"label":"Product Categories"}]', [NameLabel] = N'Banner name', [OrderBy] = N'sort', [OrderDescending] = 0, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'category-banners' AND [Deleted] = 0;

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = '7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentCategories] ([Id],[ComponentId],[Name],[Slug],[Summary],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), N'Blog', N'blog', NULL, 0, 1, 0, '2020-04-07T13:28:22', '2020-05-29T11:48:55');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = '2031ca58-ad0f-4152-ab09-cb9e2798a173') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentCategories] ([Id],[ComponentId],[Name],[Slug],[Summary],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('2031ca58-ad0f-4152-ab09-cb9e2798a173', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), N'Product Information', N'product-information', NULL, 1, 1, 0, '2020-04-07T13:28:36', '2020-10-01T12:50:29');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = '91828343-4173-4dee-a7e9-b6cd78b88ceb') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentCategories] ([Id],[ComponentId],[Name],[Slug],[Summary],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('91828343-4173-4dee-a7e9-b6cd78b88ceb', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), N'Videos', N'videos', NULL, 2, 1, 0, '2020-04-07T13:28:51', '2020-05-29T11:49:10');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '032a9816-1722-47cd-a242-cfe2aa32480c') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('032a9816-1722-47cd-a242-cfe2aa32480c', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0), NULL, N'Fast Local FFL Dealer Lookup', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p>Blue Ridge Supplies'' fast and easy FFL lookup helps you find the nearest licensed dealer for accepting your firearms transfer and completing your online order.</p>', NULL, NULL, NULL, 0, N'fa-map-marker', NULL, NULL, NULL, NULL, 0, '2020-04-07T17:32:00', NULL, 0, 1, 0, '2020-04-07T17:32:45', '2021-02-18T13:30:33');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '3a1ce00d-d9dc-4187-ace5-6578261a2295') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3a1ce00d-d9dc-4187-ace5-6578261a2295', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0), NULL, N'Safe & Secure Checkout Process', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p>The security of your financial data is important to us. Blue Ridge Supplies'' website utilizes a secure payment process that protects your credit card data as it''s transmitted online.</p>', NULL, NULL, NULL, 0, N'fa-credit-card', NULL, NULL, NULL, NULL, 0, '2020-04-07T17:32:00', NULL, 1, 1, 0, '2020-04-07T17:33:24', '2021-02-18T13:30:45');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'd957cacc-a8f0-4b3d-a8c9-d73e0e0c4d73') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('d957cacc-a8f0-4b3d-a8c9-d73e0e0c4d73', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0), NULL, N'Shipping', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p>We make shipping simple. Our shipping charge allows our fulfillment team to select the fastest and best shipping service for the items in your order.&nbsp;</p>', NULL, NULL, NULL, 0, N'fa-truck', NULL, NULL, NULL, NULL, 0, '2020-04-07T17:35:00', NULL, 2, 1, 0, '2020-04-07T17:37:01', '2022-07-20T23:20:38');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'e0f1301c-166a-44dc-a9df-04e1c769d31c') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('e0f1301c-166a-44dc-a9df-04e1c769d31c', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0), NULL, N'Dedicated Customer Support', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p>We''re here to help. If you have any questions about our products, your order, or any of Blue Ridge Supplies'' services, our team is happy to guide you to the answers you need.</p>', NULL, NULL, NULL, 0, N'fa-users', NULL, NULL, NULL, NULL, 0, '2020-04-07T17:39:00', NULL, 3, 1, 0, '2020-04-07T17:44:21', '2021-02-18T13:31:01');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '16cafdfb-304f-4bcd-a26f-dc2ccfc529d1') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('16cafdfb-304f-4bcd-a26f-dc2ccfc529d1', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'William K', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><br><br><em>Very easy transaction.. thank you! Great guy to deal with!</em><br><br></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-11T12:10:00', NULL, 1, 1, 0, '2020-08-13T12:11:15', '2021-04-15T17:08:58');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'cb6e7110-0269-4cac-a3f4-32eecebb6896') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('cb6e7110-0269-4cac-a3f4-32eecebb6896', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0), NULL, N'Featured Hand Guns', NULL, N'Featured Hand Guns', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2020-08-19T08:22:00', NULL, 0, 1, 0, '2020-08-19T08:24:52', '2021-02-18T12:48:30');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '321c76d6-aa76-433d-abc5-18e66e5595d3') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('321c76d6-aa76-433d-abc5-18e66e5595d3', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0), NULL, N'Featured Long Guns', NULL, N'Featured Long Guns', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2020-08-19T08:32:00', NULL, 0, 1, 0, '2020-08-19T08:33:10', '2021-02-18T12:48:50');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '784a94ff-17f0-45d1-a6f5-a3781757bf7c') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('784a94ff-17f0-45d1-a6f5-a3781757bf7c', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0), NULL, N'Featured Accessories', NULL, N'Featured Accessories', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2020-09-15T15:43:00', NULL, 0, 1, 0, '2020-09-15T15:43:25', '2021-02-18T12:49:04');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'c5df4436-7374-4357-a510-91cfa28ee682') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('c5df4436-7374-4357-a510-91cfa28ee682', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), (SELECT [Id] FROM [CMSComponentCategories] WHERE [Id] = '7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'), N'VP9 Update', N'vp9-update', NULL, '2021-06-03T14:32:00', NULL, N'https://youtu.be/9U8YeS74cQc?t=9', 'ab8bc035-4967-4d91-a16f-7ed8e8f2dd29', NULL, NULL, NULL, N'https://hk-usa.com/heckler-koch-2020-vp9-update/', NULL, N'_self', NULL, NULL, N'<p>Heckler & Koch is pleased to announce several updates to its popular VP9 pistol for 2020. All 2020 models will include the following upgrades:</p>
    <ul><li>Updated 17-round, flush-fit magazines.</li><li>New sight configuration, which includes a high-visibility front sight and a “clean” black serrated rear.</li><li>Optics-ready cut for mini reflex sight. Sold with cap installed. Adapter plates are sold separately and are available from the HK web store.</li></ul>
    <p>“While the VP is easily the most successful pistol in the history of HK, we are still very committed to making it even better” HK-USA COO/CSO Mike Holley said. “From a business perspective, these improvements will certainly help the VP perform even better in the marketplace. But more importantly, they will make the VP pistols, and even those who shoot them, perform better in the field too.”</p>
    <p>The updated models retain all the existing features of the VP that have quickly made the VP series a class leader in ergonomics and trigger performance.</p>
    <p>The VP’s short, crisp trigger is one of the best out-of-the-box striker-fired triggers available. Additionally, the adaptable grip frame allows shooters to interchange both backstraps and side grip panels in 27 unique configurations for a custom fit.</p>
    <p>These new and existing features combine to ensure that the VP will continue to be one of the most user-friendly, shootable pistols available for years to come.</p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-02-19T14:32:00', NULL, 0, 1, 0, '2021-02-19T14:35:04', '2021-06-03T06:23:24');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'd10518ed-ec69-4545-afd1-d2c3aa8d9496') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('d10518ed-ec69-4545-afd1-d2c3aa8d9496', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), (SELECT [Id] FROM [CMSComponentCategories] WHERE [Id] = '7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'), N'S&T FIREARMS TRAINING', N'st-firearms-training', NULL, '2021-06-03T15:35:00', NULL, NULL, NULL, NULL, NULL, NULL, N'https://sightsandtrigger.com/training', NULL, N'_self', NULL, N'<p>S&T Firearms Training and Consulting LLC offers proven, realistic firearms training for the legally armed citizen and the armed professional.<br> </p>
    <p>If you want to learn how to run your gun safely, efficiently and effectively we can help.  If you are looking for adventure camp with a gun, this isn''t the place for you.</p>
    <p></p>', N'<p>S&T Firearms Training and Consulting LLC offers proven, realistic firearms training for the legally armed citizen and the armed professional.<br> </p>
    <p>If you want to learn how to run your gun safely, efficiently and effectively we can help.  If you are looking for adventure camp with a gun, this isn''t the place for you.</p>
    <p></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-06-03T15:35:00', NULL, 0, 1, 0, '2021-02-22T15:37:57', '2021-06-03T18:18:43');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'ee2de6b0-fee9-4798-a316-55a61ce828c6') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('ee2de6b0-fee9-4798-a316-55a61ce828c6', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), NULL, N'Heckler & Koch Pistol Parts', N'heckler--koch-pistol-parts', NULL, '2021-06-03T15:57:00', NULL, NULL, '1bf07eb0-6308-49c8-a4db-63ad04aee967', NULL, NULL, NULL, N'https://youtu.be/9U8YeS74cQc?t=9', NULL, N'_self', NULL, N'<p>Heckler & Koch GmbH is a German defence manufacturing company that manufactures handguns, rifles, submachine guns, and grenade launchers. The company is located in Oberndorf am Neckar in the German state of Baden-Württemberg, and also has subsidiaries in the United Kingdom, France and the United States.</p>', N'<p>Heckler & Koch GmbH is a German defence manufacturing company that manufactures handguns, rifles, submachine guns, and grenade launchers. The company is located in Oberndorf am Neckar in the German state of Baden-Württemberg, and also has subsidiaries in the United Kingdom, France and the United States.</p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-02-22T15:57:00', NULL, 0, 1, 0, '2021-02-22T15:58:43', '2021-06-03T06:21:52');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'e6455f38-4fe9-438d-a949-590a4cfa84ab') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('e6455f38-4fe9-438d-a949-590a4cfa84ab', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'George Y', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Very fast shipping! Everything perfect with this order.</em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:09:00', NULL, 2, 1, 0, '2021-04-15T17:10:38', '2021-04-15T17:10:38');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '5b2b6ec0-8d63-4de8-a41e-0ddc5774f1d1') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('5b2b6ec0-8d63-4de8-a41e-0ddc5774f1d1', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'James M', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Great service and items arrived as described.</em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:10:00', NULL, 3, 1, 0, '2021-04-15T17:11:31', '2021-04-15T17:11:31');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = 'a3a52f43-18f7-42d4-a2bd-8fd033dc5b53') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('a3a52f43-18f7-42d4-a2bd-8fd033dc5b53', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'Ben S', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Excellent seller!!! Item was perfect and well packaged with fast shipping and great communication. Would definitely buy from again. A+++++</em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:11:00', NULL, 4, 1, 0, '2021-04-15T17:12:35', '2021-04-15T17:12:35');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '6cb0b27d-4d94-4bd1-ab22-bd2bb920b5c8') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('6cb0b27d-4d94-4bd1-ab22-bd2bb920b5c8', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'Paul K', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Excellent seller. Fast shipping and good with communication.</em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:13:00', NULL, 5, 1, 0, '2021-04-15T17:13:36', '2021-04-15T17:13:36');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '3ae49832-b584-4457-a947-acffa36842f1') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3ae49832-b584-4457-a947-acffa36842f1', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'CurioRifleman', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Excellent product. Very pleased with the packaging and the shipping. Thank you,</em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:14:00', NULL, 6, 1, 0, '2021-04-15T17:15:37', '2021-04-15T17:15:37');

    IF NOT EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = '14ae9853-f28f-4b25-abc5-92378b4e5c52') AND (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0) IS NOT NULL
    INSERT INTO [CMSComponentEntries] ([Id],[ComponentId],[CategoryId],[Name],[Slug],[Subtitle],[Date],[Date2],[VideoUrl],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Url],[UrlLabel],[UrlTarget],[DocumentMediaId],[Summary],[Body],[Email],[Phone],[AltYn],[Alt1],[Alt2],[Alt3],[Alt4],[Tags],[IsFeatured],[ActiveAtUtc],[ExpireAtUtc],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('14ae9853-f28f-4b25-abc5-92378b4e5c52', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), NULL, N'Theo H', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'<p><em>Several deals done all A++++,&nbsp;<br><em>Awesome guy to deal with</em><br><em>Would use him again and again</em><br><br></em></p>', NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, '2021-04-15T17:15:00', NULL, 7, 1, 0, '2021-04-15T17:17:29', '2021-04-15T17:17:29');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgets] WHERE [Id] = 'a2afe725-a654-4601-ad18-a7a5e39679db')
    INSERT INTO [CMSWidgets] ([Id],[ComponentId],[Name],[Title],[Summary],[Body],[CssClass],[Template],[FeaturedOnly],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Embed],[Styles],[Scripts],[OrderBy],[OrderDescending],[Limit],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('a2afe725-a654-4601-ad18-a7a5e39679db', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0), N'Latest Media', NULL, NULL, NULL, NULL, N'latest-media', 0, 'c65a9528-2b2a-480b-a126-4bff03b30e6f', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 3, 0, 0, 0, '2020-04-07T15:19:58', '2022-02-14T11:08:20');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgets] WHERE [Id] = '6e8e9e25-9183-42a9-a76e-fcbfb28cb90f')
    INSERT INTO [CMSWidgets] ([Id],[ComponentId],[Name],[Title],[Summary],[Body],[CssClass],[Template],[FeaturedOnly],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Embed],[Styles],[Scripts],[OrderBy],[OrderDescending],[Limit],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('6e8e9e25-9183-42a9-a76e-fcbfb28cb90f', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0), N'Why Choose Blue Ridge Supplies?', NULL, NULL, NULL, NULL, N'features-section', 0, 'e82bde51-3416-4a47-a169-2c3e7659d2f0', N'Blue Ridge Supplies | H&K Firearms', NULL, NULL, NULL, NULL, NULL, NULL, 0, 100, 1, 1, 0, '2020-04-07T17:31:29', '2021-02-19T19:04:09');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgets] WHERE [Id] = '9ccedd26-5923-4709-a182-604c45c79685')
    INSERT INTO [CMSWidgets] ([Id],[ComponentId],[Name],[Title],[Summary],[Body],[CssClass],[Template],[FeaturedOnly],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Embed],[Styles],[Scripts],[OrderBy],[OrderDescending],[Limit],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('9ccedd26-5923-4709-a182-604c45c79685', NULL, N'Historical Ads', NULL, NULL, NULL, NULL, N'image-carousel', 0, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 100, 2, 1, 0, '2020-05-28T12:38:18', '2020-05-28T12:38:18');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgets] WHERE [Id] = '9b50f6d9-c491-46d3-ac63-41df9324bacb')
    INSERT INTO [CMSWidgets] ([Id],[ComponentId],[Name],[Title],[Summary],[Body],[CssClass],[Template],[FeaturedOnly],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Embed],[Styles],[Scripts],[OrderBy],[OrderDescending],[Limit],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('9b50f6d9-c491-46d3-ac63-41df9324bacb', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0), N'Testimonials Full', NULL, NULL, NULL, NULL, N'testimonials-full-fader', 0, '1ecc7e5d-747d-4ae2-a0c4-cf838722ea18', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 100, 3, 1, 0, '2020-08-05T09:55:56', '2021-02-19T20:03:39');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgets] WHERE [Id] = '3f08e559-0fd0-4a8c-a1dd-81740ff7e78c')
    INSERT INTO [CMSWidgets] ([Id],[ComponentId],[Name],[Title],[Summary],[Body],[CssClass],[Template],[FeaturedOnly],[ImageMediaId],[ImageAlt],[Image2MediaId],[Image2Alt],[Embed],[Styles],[Scripts],[OrderBy],[OrderDescending],[Limit],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f08e559-0fd0-4a8c-a1dd-81740ff7e78c', (SELECT TOP 1 [Id] FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0), N'Related Products', NULL, NULL, NULL, NULL, N'page-related-products', 0, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 100, 4, 1, 0, '2020-08-05T09:57:01', '2020-08-05T09:57:01');

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [Id] = 'fed10fb7-a46c-4458-aba5-4df74c5f1776') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [WidgetId] = '6e8e9e25-9183-42a9-a76e-fcbfb28cb90f' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0))
    INSERT INTO [CMSWidgetPages] ([Id],[WidgetId],[PageId],[Heading],[Summary],[CssClass],[Location],[DisplayOrder])
    VALUES ('fed10fb7-a46c-4458-aba5-4df74c5f1776', '6e8e9e25-9183-42a9-a76e-fcbfb28cb90f', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0), NULL, NULL, NULL, N'after_content', 1);

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [Id] = 'f23753b4-8d45-443c-ac78-25a7cd5f3560') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [WidgetId] = '9b50f6d9-c491-46d3-ac63-41df9324bacb' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0))
    INSERT INTO [CMSWidgetPages] ([Id],[WidgetId],[PageId],[Heading],[Summary],[CssClass],[Location],[DisplayOrder])
    VALUES ('f23753b4-8d45-443c-ac78-25a7cd5f3560', '9b50f6d9-c491-46d3-ac63-41df9324bacb', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0), NULL, NULL, NULL, N'after_content', 1);

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [Id] = '22b6e3f9-3abc-49f8-af57-321b9e13d9cf') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [WidgetId] = '3f08e559-0fd0-4a8c-a1dd-81740ff7e78c' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0))
    INSERT INTO [CMSWidgetPages] ([Id],[WidgetId],[PageId],[Heading],[Summary],[CssClass],[Location],[DisplayOrder])
    VALUES ('22b6e3f9-3abc-49f8-af57-321b9e13d9cf', '3f08e559-0fd0-4a8c-a1dd-81740ff7e78c', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'shipping-returns' AND [Deleted] = 0), NULL, NULL, NULL, N'after_content', 2);

    IF NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [Id] = 'e40a9f0c-5d21-424b-a0c8-806c5939f7ae') AND (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0) IS NOT NULL
     AND NOT EXISTS (SELECT 1 FROM [CMSWidgetPages] WHERE [WidgetId] = 'a2afe725-a654-4601-ad18-a7a5e39679db' AND [PageId] = (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0))
    INSERT INTO [CMSWidgetPages] ([Id],[WidgetId],[PageId],[Heading],[Summary],[CssClass],[Location],[DisplayOrder])
    VALUES ('e40a9f0c-5d21-424b-a0c8-806c5939f7ae', 'a2afe725-a654-4601-ad18-a7a5e39679db', (SELECT TOP 1 [Id] FROM [CMSPages] WHERE [Slug] = N'home-page' AND [Deleted] = 0), NULL, NULL, NULL, N'after_content', 2);

    IF NOT EXISTS (SELECT 1 FROM [OverlayCampaigns] WHERE [Id] = '1db9e87e-e35a-4900-a275-0019525b444d')
    INSERT INTO [OverlayCampaigns] ([Id],[Name],[Type],[CookieLifeDays],[DelayType],[DelaySeconds],[DelayPageViews],[Sequence],[LoginRequired],[Targeting],[ActiveFlag],[UrlWhitelist],[UrlBlacklist],[ActiveAtUtc],[ExpireAtUtc],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('1db9e87e-e35a-4900-a275-0019525b444d', N'Newsletter Signup', N'newsletter', 30, N'none', 0, 0, NULL, 0, 1, NULL, NULL, NULL, '2020-05-20T07:16:00', NULL, 1, 0, '2020-05-20T07:17:45', '2021-02-28T17:19:13');

    IF NOT EXISTS (SELECT 1 FROM [OverlayCampaigns] WHERE [Id] = '28a43a29-d00d-4d3b-a7a9-96c03bdb58be')
    INSERT INTO [OverlayCampaigns] ([Id],[Name],[Type],[CookieLifeDays],[DelayType],[DelaySeconds],[DelayPageViews],[Sequence],[LoginRequired],[Targeting],[ActiveFlag],[UrlWhitelist],[UrlBlacklist],[ActiveAtUtc],[ExpireAtUtc],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('28a43a29-d00d-4d3b-a7a9-96c03bdb58be', N'Top Banner Notice', N'top-banner', 1, N'none', 0, 0, NULL, 0, 1, NULL, NULL, NULL, '2022-06-13T10:05:00', NULL, 1, 0, '2022-06-13T10:05:56', '2022-06-13T10:05:56');

    IF NOT EXISTS (SELECT 1 FROM [Overlays] WHERE [Id] = 'ec51137e-f0ab-4934-a98b-197d172e114c')
    INSERT INTO [Overlays] ([Id],[CampaignId],[Name],[Template],[CloseShow],[CloseOffClick],[CloseLinkText],[Trigger],[ScrollTo],[ClickTracking],[Screens],[AgeRestriction],[BannerHeight],[MaskColor],[BodyColor],[BodyBorder],[BodyBorderRadius],[BodyMaxWidth],[BodyTextColor],[BodyHeadersColor],[BodyLinkColor],[Styles],[Url],[CssClass],[Body],[BackgroundImageMediaId],[MainImageMediaId],[Views],[Conversions],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('ec51137e-f0ab-4934-a98b-197d172e114c', '1db9e87e-e35a-4900-a275-0019525b444d', N'Corner Signup', N'newsletter-corner', 1, 0, N'x', NULL, NULL, NULL, N'desktop_mobile', NULL, NULL, NULL, N'#ed1c24', NULL, NULL, NULL, N'#FFFFFF', N'#FFFFFF', N'#EDEDED', N'<style>
    #edz-ov-ec51137e-f0ab-4934-a98b-197d172e114c .edz-ov-body .field-hold{position:relative;}
    #edz-ov-ec51137e-f0ab-4934-a98b-197d172e114c .edz-ov-body .field-hold .btn{position:absolute; top:0; right:0; padding:11px 6px; font-size:11px;}
    #edz-ov-ec51137e-f0ab-4934-a98b-197d172e114c .edz-ov-body .field-hold .email{padding-right: 75px; font-size:12px;}
    #edz-ov-ec51137e-f0ab-4934-a98b-197d172e114c .edz-ov-body .promo-hold{position:relative;padding-top:15px;}
    #edz-ov-ec51137e-f0ab-4934-a98b-197d172e114c .edz-ov-body .edz-ov-close2{position:absolute; top:0; right:0; line-height:1em;}
    </style>', NULL, NULL, N'<h3 style="text-align: center;">DON''T MISS OUT!</h3>
    <p style="text-align: center; line-height:1.4em;">Stay updated with the latest news, product updates, and sales.</p>', NULL, NULL, 0, 0, 1, 0, '2020-08-24T10:21:19', '2021-02-28T12:25:57');

    IF NOT EXISTS (SELECT 1 FROM [Overlays] WHERE [Id] = 'bac44971-73a6-4bca-a986-16c7e97b9481')
    INSERT INTO [Overlays] ([Id],[CampaignId],[Name],[Template],[CloseShow],[CloseOffClick],[CloseLinkText],[Trigger],[ScrollTo],[ClickTracking],[Screens],[AgeRestriction],[BannerHeight],[MaskColor],[BodyColor],[BodyBorder],[BodyBorderRadius],[BodyMaxWidth],[BodyTextColor],[BodyHeadersColor],[BodyLinkColor],[Styles],[Url],[CssClass],[Body],[BackgroundImageMediaId],[MainImageMediaId],[Views],[Conversions],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('bac44971-73a6-4bca-a986-16c7e97b9481', '28a43a29-d00d-4d3b-a7a9-96c03bdb58be', N'Vacation Notice', N'banner', 1, 1, N'X', NULL, NULL, NULL, N'desktop_mobile', NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'#ffffff', NULL, N'#ffffff', NULL, NULL, NULL, N'<p><br><br><span style="font-size: 28px;"><strong><span style="font-size: 30px;">All orders will be shipped only to the billing address associated with your credit card. Orders with mismatched addresses will be cancelled.</span></strong></span><span style="font-size: 18px;"><br><br><strong>Exception:</strong> Firearms will be shipped to your designated <strong>LGS (Licensed Gun Store)</strong> in accordance with applicable laws.</span><br><strong><span style="font-size: 18px;"><span style="font-size: 20px;"><span style="color: rgb(192, 80, 77);"><br></span></span></span></strong></p>
    <ul><li><span style="font-size: 18px;"><span style="font-size: 20px;"><span style="color: rgb(192, 80, 77);">Orders shipping to restricted states may be <strong>limited or canceled,</strong>&nbsp;based on applicable law</span></span></span></li><li><span style="font-size: 18px;"><span style="font-size: 20px;"><span style="color: rgb(192, 80, 77);">California Residents , orders will be only shipped to&nbsp;designated <strong>LGS (Licensed Gun Store)</strong> in accordance with applicable laws&nbsp;.</span></span></span></li></ul>
    <p></p>
    <p><span style="font-size: 24px;"><span style="font-size: 28px;"><span style="font-size: 18px;"><br>I am having a knee replacement surgery, there will be no shipment from June 9th to June 16th , My sincere apologies . However if I feel better I will get all order shipped sooner .</span></span></span></p><p><span style="font-size: 24px;"><span style="font-size: 28px;"><span style="font-size: 18px;">Update :::&nbsp;6/12 I will be shipping all order starting Monday 6/15</span></span></span></p>
    <p><span style="font-size: 24px;"><span style="font-size: 28px;"></span></span></p>
    <p></p>
    <p><strong><br></strong></p>', NULL, NULL, 0, 0, 1, 0, '2022-06-13T10:07:02', '2026-06-12T15:58:45');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095301_ImportPhpLayoutContent'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202095301_ImportPhpLayoutContent', N'9.0.0');
END;

COMMIT;
GO

