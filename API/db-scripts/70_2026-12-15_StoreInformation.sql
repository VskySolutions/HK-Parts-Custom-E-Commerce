/* =====================================================================================
 Store Information (PHP /echo/store, single store) - migration 20261215061028_AddStoreInformation.
 Safe to re-run.
 Schema : Stores.DisplayName (PHP display_name, email token {{storeName}}) and Stores.Hours (free-text hours,
          email token {{storeHours}}).
 Data   : the shared email footer gains {{storeContactBlock}} ("Customer service: phone (hours) - email"),
          only in templates that still carry the seeded footer.
 Setting: Stores.MultiStoreEnabled (PlatformSettings) is not inserted; missing = false = single-store mode.
 The PHP display name / hours are imported by php-migration/M01_Setup.sql.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215061028_AddStoreInformation'
)
BEGIN
    ALTER TABLE [Stores] ADD [DisplayName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215061028_AddStoreInformation'
)
BEGIN
    ALTER TABLE [Stores] ADD [Hours] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215061028_AddStoreInformation'
)
BEGIN
    UPDATE [EmailTemplates] SET [HtmlBody] = REPLACE([HtmlBody], N'{{footerAddress}}</p>', N'{{footerAddress}}</p>{{storeContactBlock}}') WHERE [HtmlBody] LIKE N'%{{footerAddress}}</p>%' AND [HtmlBody] NOT LIKE N'%{{storeContactBlock}}%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215061028_AddStoreInformation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215061028_AddStoreInformation', N'9.0.0');
END;

COMMIT;
GO

