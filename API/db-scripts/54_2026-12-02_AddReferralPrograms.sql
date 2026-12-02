/* =====================================================================================
 Referral -> Programs (PHP edreamz/referral) — migration 20261202092215_AddReferralPrograms
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 New tables : ReferralLinks   (PHP referral_link; LegacyId = PHP id)
              ReferralVisits  (PHP referral_visit)
 New columns: Carts.ReferralLinkId, Orders.ReferralLinkId (PHP ecomm_quote / ecomm_order .referral_link_id)
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    ALTER TABLE [Orders] ADD [ReferralLinkId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    ALTER TABLE [Carts] ADD [ReferralLinkId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE TABLE [ReferralLinks] (
        [Id] uniqueidentifier NOT NULL,
        [ProgramName] nvarchar(50) NOT NULL,
        [LinkType] nvarchar(50) NOT NULL,
        [Slug] nvarchar(255) NOT NULL,
        [RedirectTo] nvarchar(255) NOT NULL,
        [Clicks] int NOT NULL,
        [UniqueClicks] int NOT NULL,
        [Conversions] int NOT NULL,
        [DiscountId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        [LegacyId] int NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ReferralLinks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReferralLinks_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE TABLE [ReferralVisits] (
        [Id] uniqueidentifier NOT NULL,
        [ReferralLinkId] uniqueidentifier NOT NULL,
        [IpAddress] nvarchar(100) NULL,
        [VisitorId] nvarchar(100) NOT NULL,
        [VisitedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ReferralVisits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReferralVisits_ReferralLinks_ReferralLinkId] FOREIGN KEY ([ReferralLinkId]) REFERENCES [ReferralLinks] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE INDEX [IX_Orders_ReferralLinkId] ON [Orders] ([ReferralLinkId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE INDEX [IX_ReferralLinks_DiscountId] ON [ReferralLinks] ([DiscountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE INDEX [IX_ReferralLinks_LegacyId] ON [ReferralLinks] ([LegacyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReferralLinks_Slug] ON [ReferralLinks] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    CREATE INDEX [IX_ReferralVisits_ReferralLinkId_VisitorId] ON [ReferralVisits] ([ReferralLinkId], [VisitorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202092215_AddReferralPrograms'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202092215_AddReferralPrograms', N'9.0.0');
END;

COMMIT;
GO

