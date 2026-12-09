/* =====================================================================================
 System Settings — built-in PHP settings (EzSeedCore 3.4 / 6.1): 44 "all stores" rows that tune the
 Pages, Marketing Panels and CTAs editors (field labels, helper text, hide switches).
 Mirrors SystemSettingCatalog.Build(); the API also adds any missing ones at startup.
 Data only, no schema change. Idempotent: inserts only codes the "all stores" scope lacks; never touches values.
===================================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON; -- required: SystemSettings has filtered unique indexes
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_class_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Class Label', N'page_class_label', NULL, N'Pages editor. Blank = "Custom class".', N'field', NULL, N'half', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_class_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Class Helper', N'page_class_helper', NULL, N'Pages editor: text shown under the custom class field.', N'field', NULL, N'half', 2, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_short_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Short Label', N'page_short_label', NULL, N'Pages editor. Blank = "Short description".', N'field', NULL, N'half', 3, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_short_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Short Helper', N'page_short_helper', NULL, N'Pages editor: text shown under the short description field.', N'field', NULL, N'half', 4, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_body_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Body Label', N'page_body_label', NULL, N'Pages editor. Blank = "Body".', N'field', NULL, N'half', 5, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_body_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Body Helper', N'page_body_helper', NULL, N'Pages editor: text shown under the body field.', N'field', NULL, N'half', 6, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_image1_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Image 1 Label', N'page_image1_label', NULL, N'Pages editor. Blank = "Header image".', N'field', NULL, N'half', 7, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_image1_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Image 1 Helper', N'page_image1_helper', NULL, N'Pages editor: text shown under the header image field.', N'field', NULL, N'half', 8, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_image2_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Image 2 Label', N'page_image2_label', NULL, N'Pages editor. Blank = "Secondary image".', N'field', NULL, N'half', 9, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_image2_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Image 2 Helper', N'page_image2_helper', NULL, N'Pages editor: text shown under the secondary image field.', N'field', NULL, N'half', 10, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_embed_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Embed Label', N'page_embed_label', NULL, N'Pages editor. Blank = "Embed object".', N'field', NULL, N'half', 11, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_embed_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Labels / Helpers', N'blue', N'Embed Helper', N'page_embed_helper', NULL, N'Pages editor: text shown under the embed object field.', N'field', NULL, N'half', 12, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_hide_class')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Hide Fields', N'purple', N'Hide Class', N'page_hide_class', N'0', N'Hides the field on the Pages editor.', N'select', N'0,No|1,Yes', N'half', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_hide_short')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Hide Fields', N'purple', N'Hide Short', N'page_hide_short', N'0', N'Hides the field on the Pages editor.', N'select', N'0,No|1,Yes', N'half', 2, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_hide_image1')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Hide Fields', N'purple', N'Hide Image 1', N'page_hide_image1', N'0', N'Hides the field on the Pages editor.', N'select', N'0,No|1,Yes', N'half', 3, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_hide_image2')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Hide Fields', N'purple', N'Hide Image 2', N'page_hide_image2', N'0', N'Hides the field on the Pages editor.', N'select', N'0,No|1,Yes', N'half', 4, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'page_hide_embed')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Content', N'Page Hide Fields', N'purple', N'Hide Embed', N'page_hide_embed', N'0', N'Hides the field on the Pages editor.', N'select', N'0,No|1,Yes', N'half', 5, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_class_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Class Label', N'panels_class_label', NULL, N'Marketing Panels editor. Blank = "Custom class".', N'field', NULL, N'half', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_class_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Class Helper', N'panels_class_helper', NULL, N'Marketing Panels editor: text shown under the custom class field.', N'field', NULL, N'half', 2, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_caption_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Caption Label', N'panels_caption_label', NULL, N'Marketing Panels editor. Blank = "Caption".', N'field', NULL, N'half', 3, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_caption_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Caption Helper', N'panels_caption_helper', NULL, N'Marketing Panels editor: text shown under the caption field.', N'field', NULL, N'half', 4, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_image1_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Image 1 Label', N'panels_image1_label', NULL, N'Marketing Panels editor. Blank = "Panel image".', N'field', NULL, N'half', 5, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_image1_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Image 1 Helper', N'panels_image1_helper', NULL, N'Marketing Panels editor: text shown under the panel image field.', N'field', NULL, N'half', 6, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_image2_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Image 2 Label', N'panels_image2_label', NULL, N'Marketing Panels editor. Blank = "Secondary image".', N'field', NULL, N'half', 7, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_image2_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Image 2 Helper', N'panels_image2_helper', NULL, N'Marketing Panels editor: text shown under the secondary image field.', N'field', NULL, N'half', 8, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_video_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Video Label', N'panels_video_label', NULL, N'Marketing Panels editor. Blank = "Video URL".', N'field', NULL, N'half', 9, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_video_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Video Helper', N'panels_video_helper', NULL, N'Marketing Panels editor: text shown under the video url field.', N'field', NULL, N'half', 10, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_upload_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Upload Label', N'panels_upload_label', NULL, N'Marketing Panels editor. Blank = "Downloadable file".', N'field', NULL, N'half', 11, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_upload_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Panels Labels / Helpers', N'red', N'Upload Helper', N'panels_upload_helper', NULL, N'Marketing Panels editor: text shown under the downloadable file field.', N'field', NULL, N'half', 12, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_class_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Class Label', N'ctas_class_label', NULL, N'CTAs editor. Blank = "Custom class".', N'field', NULL, N'half', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_class_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Class Helper', N'ctas_class_helper', NULL, N'CTAs editor: text shown under the custom class field.', N'field', NULL, N'half', 2, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_content_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Content Label', N'ctas_content_label', NULL, N'CTAs editor. Blank = "Content".', N'field', NULL, N'half', 3, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_content_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Content Helper', N'ctas_content_helper', NULL, N'CTAs editor: text shown under the content field.', N'field', NULL, N'half', 4, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_image1_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Image 1 Label', N'ctas_image1_label', NULL, N'CTAs editor. Blank = "Image".', N'field', NULL, N'half', 5, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_image1_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Image 1 Helper', N'ctas_image1_helper', NULL, N'CTAs editor: text shown under the image field.', N'field', NULL, N'half', 6, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_image2_label')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Image 2 Label', N'ctas_image2_label', NULL, N'CTAs editor. Blank = "Secondary image".', N'field', NULL, N'half', 7, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_image2_helper')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'CTAs Labels / Helpers', N'orange', N'Image 2 Helper', N'ctas_image2_helper', NULL, N'CTAs editor: text shown under the secondary image field.', N'field', NULL, N'half', 8, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_hide_class')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide CTAs Class', N'ctas_hide_class', N'0', N'Hides the field on the CTAs editor.', N'select', N'0,No|1,Yes', N'half', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_hide_content')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide CTAs Content', N'ctas_hide_content', N'0', N'Hides the field on the CTAs editor.', N'select', N'0,No|1,Yes', N'half', 2, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_hide_image1')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide CTAs Image 1', N'ctas_hide_image1', N'0', N'Hides the field on the CTAs editor.', N'select', N'0,No|1,Yes', N'half', 3, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'ctas_hide_image2')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide CTAs Image 2', N'ctas_hide_image2', N'0', N'Hides the field on the CTAs editor.', N'select', N'0,No|1,Yes', N'half', 4, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_hide_class')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide Panels Class', N'panels_hide_class', N'0', N'Hides the field on the Marketing Panels editor.', N'select', N'0,No|1,Yes', N'half', 5, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_hide_caption')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide Panels Caption', N'panels_hide_caption', N'0', N'Hides the field on the Marketing Panels editor.', N'select', N'0,No|1,Yes', N'half', 6, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [SystemSettings] WHERE [StoreId] IS NULL AND [Code] = N'panels_hide_image2')
    INSERT INTO [SystemSettings] ([Id],[StoreId],[Tab],[Group],[GroupColor],[Name],[Code],[Value],[Helper],[Type],[OptionsSelect],[Size],[Sort],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), NULL, N'Marketing', N'Marketing Hide Fields', N'purple', N'Hide Panels Image 2', N'panels_hide_image2', N'0', N'Hides the field on the Marketing Panels editor.', N'select', N'0,No|1,Yes', N'half', 7, SYSUTCDATETIME(), SYSUTCDATETIME());
COMMIT TRANSACTION;
