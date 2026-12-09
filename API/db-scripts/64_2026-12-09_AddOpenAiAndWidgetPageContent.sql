/* =====================================================================================
 CMS Pages PHP parity - migration 20261209095028_AddOpenAiAndWidgetPageContent. Safe to re-run.

 Schema : Credentials_OpenAi (new table): OpenAI API key for the SEO "Generate" button
          (PHP setting open_ai_key_edreamz). Added under Integrations -> AI -> OpenAI.
          CMSWidgetPages: Body, ImageMediaId, ImageAlt, Image2MediaId, Image2Alt, CategoryId
          (PHP components_widget_pages body/image/image2/image_alt/image2_alt/category:
          per-page widget content on Pages -> Widgets).
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [Body] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [CategoryId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [Image2Alt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [Image2MediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [ImageAlt] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD [ImageMediaId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    CREATE TABLE [Credentials_OpenAi] (
        [Id] uniqueidentifier NOT NULL,
        [BaseUrl] nvarchar(500) NULL,
        [ApiKey] nvarchar(max) NULL,
        [Model] nvarchar(100) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        CONSTRAINT [PK_Credentials_OpenAi] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    CREATE INDEX [IX_CMSWidgetPages_CategoryId] ON [CMSWidgetPages] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    CREATE INDEX [IX_CMSWidgetPages_Image2MediaId] ON [CMSWidgetPages] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    CREATE INDEX [IX_CMSWidgetPages_ImageMediaId] ON [CMSWidgetPages] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD CONSTRAINT [FK_CMSWidgetPages_CMSComponentCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [CMSComponentCategories] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD CONSTRAINT [FK_CMSWidgetPages_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    ALTER TABLE [CMSWidgetPages] ADD CONSTRAINT [FK_CMSWidgetPages_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209095028_AddOpenAiAndWidgetPageContent'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209095028_AddOpenAiAndWidgetPageContent', N'9.0.0');
END;

COMMIT;
GO

