/* =====================================================================================
 CMS → Pages (PHP Pages module parity) — migration 20261203112736_AddCmsPagePhpSettings.
 GENERATED with `dotnet ef migrations script --idempotent` (a GO was added before the data block so it compiles
 against the new columns). Do not hand-edit — regenerate. Safe to re-run.

 CMSPages      : ParentId (sub-pages), Template (view template), CssClass, MenuText (navigation text),
                 DisplayInSitemap, ShortDescription, ImageMediaId/ImageAlt, Image2MediaId/Image2Alt, Embed,
                 Styles, Scripts, ActiveAtUtc/ExpireAtUtc, CanEdit/CanDelete/CanEditUrl/CanStyle/CanScript/
                 CanHaveSubpages ("Edreamz only" settings), TabsJson (Tabs tab), ExtraJson (page attributes).
 New table     : CMSPageDrafts (drafts and restore points, PHP content_pages_drafts).
 Data          : contact-us → "content" template, home-page → "home" template (as in PHP), and the PHP
                 Sitemap page (/sitemap, "sitemap" template) is added when missing.
 Page attribute settings live in PlatformSettings key Cms.PageAttributes (created on first save).
 ===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ActiveAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanDelete] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanEdit] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanEditUrl] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanHaveSubpages] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanScript] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CanStyle] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [CssClass] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [DisplayInSitemap] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Embed] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ExpireAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ExtraJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Image2Alt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Image2MediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ImageAlt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ImageMediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [MenuText] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ParentId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Scripts] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [ShortDescription] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Styles] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [TabsJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD [Template] nvarchar(50) NOT NULL DEFAULT N'1column';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    CREATE TABLE [CMSPageDrafts] (
        [Id] uniqueidentifier NOT NULL,
        [PageId] uniqueidentifier NOT NULL,
        [Name] nvarchar(300) NOT NULL,
        [DraftType] nvarchar(20) NOT NULL,
        [ContentJson] nvarchar(max) NOT NULL,
        [CreatedByName] nvarchar(256) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSPageDrafts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSPageDrafts_CMSPages_PageId] FOREIGN KEY ([PageId]) REFERENCES [CMSPages] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSPages_Image2MediaId] ON [CMSPages] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSPages_ImageMediaId] ON [CMSPages] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSPages_ParentId_DisplayOrder] ON [CMSPages] ([ParentId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSPageDrafts_PageId_CreatedOnUtc] ON [CMSPageDrafts] ([PageId], [CreatedOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD CONSTRAINT [FK_CMSPages_CMSPages_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [CMSPages] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD CONSTRAINT [FK_CMSPages_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    ALTER TABLE [CMSPages] ADD CONSTRAINT [FK_CMSPages_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id]);
END;

GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN

    UPDATE [CMSPages] SET [Template] = N'content' WHERE [Slug] = N'contact-us' AND [Template] = N'1column';
    UPDATE [CMSPages] SET [Template] = N'home' WHERE [Slug] = N'home-page' AND [Template] = N'1column';
    IF NOT EXISTS (SELECT 1 FROM [CMSPages] WHERE [Slug] = N'sitemap' AND [Deleted] = 0)
    INSERT INTO [CMSPages] ([Id],[Title],[Slug],[Body],[Status],[PageGroupId],[DisplayOrder],[ShowInTopBar],[ShowInFooter],[IsSystemPage],[Deleted],[CreatedOnUtc],[UpdatedOnUtc],[Template],[DisplayInSitemap])
    VALUES ('5b1e1a3c-6d43-4f0e-9c1d-29a1c0de0029', N'Sitemap', N'sitemap', NULL, 1, NULL, 8, 0, 0, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME(), N'sitemap', 0);

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203112736_AddCmsPagePhpSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203112736_AddCmsPagePhpSettings', N'9.0.0');
END;

COMMIT;
GO

