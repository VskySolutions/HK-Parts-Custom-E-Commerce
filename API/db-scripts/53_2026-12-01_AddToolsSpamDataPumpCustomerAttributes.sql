/* =====================================================================================
 Tools + Settings parity — migration 20261201132909_AddToolsSpamDataPumpCustomerAttributes
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 New tables : CustomerAttributes, CustomerAttributeChoices, CustomerAttributeValues
                                    (Settings → Customers → Attributes)
              SpamLogEntries        (Tools → Spam Filter log)
              DataBatches, DataBatchErrors (Tools → Data Pump → Status)
 Settings   : Catalog.*, Reviews.*, Yotpo.*, Search.*, Admin.Products.* (Catalog Config),
              Spam.*, GoogleShopping.* are PlatformSettings created on first save (no seed).
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [CustomerAttributes] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Type] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CustomerAttributes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [DataBatches] (
        [Id] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [FileName] nvarchar(260) NULL,
        [Status] int NOT NULL,
        [Processed] int NOT NULL,
        [Updated] int NOT NULL,
        [Skipped] int NOT NULL,
        [Summary] nvarchar(500) NULL,
        [StartedBy] nvarchar(256) NULL,
        [StartedOnUtc] datetime2 NOT NULL,
        [FinishedOnUtc] datetime2 NULL,
        CONSTRAINT [PK_DataBatches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [SpamLogEntries] (
        [Id] uniqueidentifier NOT NULL,
        [IpAddress] nvarchar(64) NULL,
        [Email] nvarchar(256) NULL,
        [FormType] nvarchar(50) NOT NULL,
        [Reason] nvarchar(30) NOT NULL,
        [ContentJson] nvarchar(max) NOT NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SpamLogEntries] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [CustomerAttributeChoices] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerAttributeId] uniqueidentifier NOT NULL,
        [Value] nvarchar(255) NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_CustomerAttributeChoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomerAttributeChoices_CustomerAttributes_CustomerAttributeId] FOREIGN KEY ([CustomerAttributeId]) REFERENCES [CustomerAttributes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [CustomerAttributeValues] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [CustomerAttributeId] uniqueidentifier NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CustomerAttributeValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomerAttributeValues_CustomerAttributes_CustomerAttributeId] FOREIGN KEY ([CustomerAttributeId]) REFERENCES [CustomerAttributes] ([Id]),
        CONSTRAINT [FK_CustomerAttributeValues_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE TABLE [DataBatchErrors] (
        [Id] uniqueidentifier NOT NULL,
        [DataBatchId] uniqueidentifier NOT NULL,
        [Row] int NOT NULL,
        [Sku] nvarchar(100) NULL,
        [Message] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_DataBatchErrors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DataBatchErrors_DataBatches_DataBatchId] FOREIGN KEY ([DataBatchId]) REFERENCES [DataBatches] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_CustomerAttributeChoices_CustomerAttributeId_SortOrder] ON [CustomerAttributeChoices] ([CustomerAttributeId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomerAttributes_Code] ON [CustomerAttributes] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_CustomerAttributeValues_CustomerAttributeId] ON [CustomerAttributeValues] ([CustomerAttributeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomerAttributeValues_CustomerId_CustomerAttributeId] ON [CustomerAttributeValues] ([CustomerId], [CustomerAttributeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_DataBatchErrors_DataBatchId_Row] ON [DataBatchErrors] ([DataBatchId], [Row]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_DataBatches_StartedOnUtc] ON [DataBatches] ([StartedOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_SpamLogEntries_CreatedOnUtc] ON [SpamLogEntries] ([CreatedOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    CREATE INDEX [IX_SpamLogEntries_Email_IpAddress_CreatedOnUtc] ON [SpamLogEntries] ([Email], [IpAddress], [CreatedOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201132909_AddToolsSpamDataPumpCustomerAttributes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201132909_AddToolsSpamDataPumpCustomerAttributes', N'9.0.0');
END;

COMMIT;
GO

