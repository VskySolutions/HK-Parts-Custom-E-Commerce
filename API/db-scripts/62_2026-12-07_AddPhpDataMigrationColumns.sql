/* =====================================================================================
 PHP data migration: new columns and tables - migration 20261207124931_AddPhpDataMigrationColumns.
 Safe to re-run.

 Schema : columns and tables the live PHP data needs before the 7x_Migrate_* scripts can copy it:
          UrlRedirects, StockNotifications, FollowUpRules, FollowUpLog (new tables);
          Orders (CheckoutMethod, CustomerIp, SiteDomain, CreditTotal, Referer, FollowUpRuleId);
          PaymentRecords (CustomerIp, CartReference; OrderId now optional for payment attempts
          that never became an order); OrderStatusHistory.CustomerNotified; OrderLineItems.Weight;
          Users (FirstName, LastName); Products.AllowPromotion; ProductReviews.Reply;
          CustomerBlacklistEntries.Notes; CustomerBlacklistEvents (Note, ActorName, IpAddress);
          ContactUsEnquiries (SourceUrl, IpAddress); EmailTemplates (FromName, FromEmail);
          Overlays (EmailzSaveTo, EmailzListId, EmailzGroupId).
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Users] ADD [FirstName] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Users] ADD [LastName] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Products] ADD [AllowPromotion] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [ProductReviews] ADD [Reply] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PaymentRecords]') AND [c].[name] = N'OrderId');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [PaymentRecords] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [PaymentRecords] ALTER COLUMN [OrderId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [PaymentRecords] ADD [CartReference] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [PaymentRecords] ADD [CustomerIp] nvarchar(45) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Overlays] ADD [EmailzGroupId] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Overlays] ADD [EmailzListId] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Overlays] ADD [EmailzSaveTo] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [OrderStatusHistory] ADD [CustomerNotified] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [CheckoutMethod] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [CreditTotal] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [CustomerIp] nvarchar(45) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [FollowUpRuleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [Referer] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD [SiteDomain] nvarchar(255) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [OrderLineItems] ADD [Weight] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [EmailTemplates] ADD [FromEmail] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [EmailTemplates] ADD [FromName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [CustomerBlacklistEvents] ADD [ActorName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [CustomerBlacklistEvents] ADD [IpAddress] nvarchar(45) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [CustomerBlacklistEvents] ADD [Note] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [CustomerBlacklist] ADD [Notes] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [ContactUsEnquiries] ADD [IpAddress] nvarchar(45) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [ContactUsEnquiries] ADD [SourceUrl] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE TABLE [FollowUpRules] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [SendAfterDays] int NOT NULL,
        [SendAfterMinutes] int NOT NULL,
        [TemplateKey] nvarchar(200) NULL,
        [SenderName] nvarchar(200) NULL,
        [SenderEmail] nvarchar(256) NULL,
        [Subject] nvarchar(500) NULL,
        [CancelOnOrder] bit NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FollowUpRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE TABLE [StockNotifications] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NULL,
        [SignedUpOnUtc] datetime2 NOT NULL,
        [SentOnUtc] datetime2 NULL,
        [Status] nvarchar(20) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_StockNotifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockNotifications_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]),
        CONSTRAINT [FK_StockNotifications_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE TABLE [UrlRedirects] (
        [Id] uniqueidentifier NOT NULL,
        [SourcePath] nvarchar(450) NOT NULL,
        [TargetUrl] nvarchar(2000) NOT NULL,
        [StatusCode] int NOT NULL DEFAULT 301,
        [IsAutoGenerated] bit NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_UrlRedirects] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE TABLE [FollowUpLog] (
        [Id] uniqueidentifier NOT NULL,
        [RuleId] uniqueidentifier NOT NULL,
        [SentOnUtc] datetime2 NOT NULL,
        [Type] nvarchar(50) NULL,
        [Email] nvarchar(256) NOT NULL,
        [CartReference] nvarchar(100) NULL,
        CONSTRAINT [PK_FollowUpLog] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FollowUpLog_FollowUpRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [FollowUpRules] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_PaymentRecords_CartReference] ON [PaymentRecords] ([CartReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_Orders_FollowUpRuleId] ON [Orders] ([FollowUpRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_FollowUpLog_Email] ON [FollowUpLog] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_FollowUpLog_RuleId] ON [FollowUpLog] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_StockNotifications_CustomerId] ON [StockNotifications] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE INDEX [IX_StockNotifications_ProductId_SentOnUtc] ON [StockNotifications] ([ProductId], [SentOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UrlRedirects_SourcePath] ON [UrlRedirects] ([SourcePath]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    ALTER TABLE [Orders] ADD CONSTRAINT [FK_Orders_FollowUpRules_FollowUpRuleId] FOREIGN KEY ([FollowUpRuleId]) REFERENCES [FollowUpRules] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207124931_AddPhpDataMigrationColumns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207124931_AddPhpDataMigrationColumns', N'9.0.0');
END;

COMMIT;
GO

