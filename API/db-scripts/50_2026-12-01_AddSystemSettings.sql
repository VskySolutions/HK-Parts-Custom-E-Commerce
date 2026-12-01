/* =====================================================================================
 System Settings (PHP Settings -> System, table settings_system) — migration 20261201065605_AddSystemSettings
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 New table : SystemSettings (admin-defined settings: tab, group, colour, name, code, value,
             helper, type field/area/select, dropdown options, size, sort; StoreId NULL = all stores)
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065605_AddSystemSettings'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Id] uniqueidentifier NOT NULL,
        [StoreId] uniqueidentifier NULL,
        [Tab] nvarchar(100) NOT NULL,
        [Group] nvarchar(100) NOT NULL,
        [GroupColor] nvarchar(20) NULL,
        [Name] nvarchar(100) NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Value] nvarchar(max) NULL,
        [Helper] nvarchar(500) NULL,
        [Type] nvarchar(20) NOT NULL,
        [OptionsSelect] nvarchar(max) NULL,
        [Size] nvarchar(10) NOT NULL,
        [Sort] int NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SystemSettings_Stores_StoreId] FOREIGN KEY ([StoreId]) REFERENCES [Stores] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065605_AddSystemSettings'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SystemSettings_Code_Default] ON [SystemSettings] ([Code]) WHERE [StoreId] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065605_AddSystemSettings'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SystemSettings_StoreId_Code] ON [SystemSettings] ([StoreId], [Code]) WHERE [StoreId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065605_AddSystemSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201065605_AddSystemSettings', N'9.0.0');
END;

COMMIT;
GO

