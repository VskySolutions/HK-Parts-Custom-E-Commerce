/* =====================================================================================
 Layout → Manage Components (PHP parity, part 4) — migration 20261203092521_AddComponentPhpSettings.
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — regenerate. Safe to re-run.

 CMSComponents        : ParentId (sub-components), HoursTimezone, ExtraFieldsJson / CategoryFieldsJson
                        (Extra Fields + Extra Category Fields tabs), RelatedComponentsJson /
                        CategoryRelatedComponentsJson + SortByCategory (Associations tab), SecurityLevel /
                        SecurityType / SecurityCheckName / SecurityCheckValue / SecurityDeniedMessage (Security tab).
 CMSComponentEntries  : ParentEntryId, Address1/Address2/City/State/Zip, Latitude/Longitude, HoursJson, ExtraJson.
 CMSComponentCategories: ExtraJson.
 New table            : CMSComponentEntryRelations (entry ↔ related-component entry, PHP Component Relations).
 No data changes.
 ===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [CategoryFieldsJson] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [CategoryRelatedComponentsJson] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [ExtraFieldsJson] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [HoursTimezone] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [ParentId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [RelatedComponentsJson] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SecurityCheckName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SecurityCheckValue] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SecurityDeniedMessage] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SecurityLevel] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SecurityType] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD [SortByCategory] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Address1] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Address2] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [City] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [ExtraJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [HoursJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Latitude] decimal(9,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Longitude] decimal(9,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [ParentEntryId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [State] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Zip] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentCategories] ADD [ExtraJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE TABLE [CMSComponentEntryRelations] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [RelatedEntryId] uniqueidentifier NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSComponentEntryRelations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntryRelations_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSComponentEntryRelations_CMSComponentEntries_RelatedEntryId] FOREIGN KEY ([RelatedEntryId]) REFERENCES [CMSComponentEntries] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSComponents_ParentId] ON [CMSComponents] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_ComponentId_ParentEntryId] ON [CMSComponentEntries] ([ComponentId], [ParentEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_ParentEntryId] ON [CMSComponentEntries] ([ParentEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentEntryRelations_EntryId_RelatedEntryId] ON [CMSComponentEntryRelations] ([EntryId], [RelatedEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntryRelations_RelatedEntryId] ON [CMSComponentEntryRelations] ([RelatedEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD CONSTRAINT [FK_CMSComponentEntries_CMSComponentEntries_ParentEntryId] FOREIGN KEY ([ParentEntryId]) REFERENCES [CMSComponentEntries] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    ALTER TABLE [CMSComponents] ADD CONSTRAINT [FK_CMSComponents_CMSComponents_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [CMSComponents] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203092521_AddComponentPhpSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203092521_AddComponentPhpSettings', N'9.0.0');
END;

COMMIT;
GO

