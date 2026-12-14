/* =====================================================================================
 Media Center PHP parity - migration 20261214093223_AddComponentCategoryPhpFields. Safe to re-run.

 Schema : CMSComponentCategories.Body / CssClass / ImageMediaId / ImageAlt / Image2MediaId / Image2Alt
          (PHP components_category Details, Custom Class, Image, Secondary Image).
          RecaptchaConfigs.ProtectComment - reCAPTCHA switch for Media Center comments.
 Data   : the Media component's "comments" field is switched on (live PHP has_comments = 1).
 Category SEO is stored in SeoMetadata with EntityType 9 (no schema change).
 PHP data for these columns is loaded by php-migration/M09_Cms.sql.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [RecaptchaConfigs] ADD [ProtectComment] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [Body] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [CssClass] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [Image2Alt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [Image2MediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [ImageAlt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [ImageMediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    CREATE INDEX [IX_CMSComponentCategories_Image2MediaId] ON [CMSComponentCategories] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    CREATE INDEX [IX_CMSComponentCategories_ImageMediaId] ON [CMSComponentCategories] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD CONSTRAINT [FK_CMSComponentCategories_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD CONSTRAINT [FK_CMSComponentCategories_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN

    UPDATE c SET FieldsJson = JSON_MODIFY(c.FieldsJson, '$[' + j.[key] + '].enabled', CAST(1 AS bit))
    FROM CMSComponents c
    CROSS APPLY OPENJSON(c.FieldsJson) j
    WHERE c.Alias = N'media' AND ISJSON(c.FieldsJson) = 1
      AND JSON_VALUE(j.value, '$.key') = N'comments'
      AND ISNULL(JSON_VALUE(j.value, '$.enabled'), N'false') <> N'true';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214093223_AddComponentCategoryPhpFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214093223_AddComponentCategoryPhpFields', N'9.0.0');
END;

COMMIT;
GO

