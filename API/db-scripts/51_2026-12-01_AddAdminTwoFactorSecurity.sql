/* =====================================================================================
 Security (PHP /echo/firewall: admin two-factor by email) — migration 20261201072939_AddAdminTwoFactorSecurity
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 New tables : TrustedLoginIps     (PHP two_factor_ip_address: verified IPs + expiry)
              TwoFactorLoginCodes (PHP two_factor_auth_codes: hashed emailed codes)
 Settings   : Security.TwoFactor.Enabled / Security.TwoFactor.ValidDays are created on first save
              (defaults: off, 365 days). The email template account.two-factor-code is seeded at startup.
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    CREATE TABLE [TrustedLoginIps] (
        [Id] uniqueidentifier NOT NULL,
        [IpAddress] nvarchar(50) NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [AuthenticatedUserId] uniqueidentifier NULL,
        [Note] nvarchar(200) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_TrustedLoginIps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TrustedLoginIps_Users_AuthenticatedUserId] FOREIGN KEY ([AuthenticatedUserId]) REFERENCES [Users] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    CREATE TABLE [TwoFactorLoginCodes] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CodeHash] nvarchar(200) NOT NULL,
        [IpAddress] nvarchar(50) NULL,
        [ExpiresOnUtc] datetime2 NOT NULL,
        [ConsumedOnUtc] datetime2 NULL,
        [FailedAttempts] int NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_TwoFactorLoginCodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    CREATE INDEX [IX_TrustedLoginIps_AuthenticatedUserId] ON [TrustedLoginIps] ([AuthenticatedUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    CREATE INDEX [IX_TrustedLoginIps_IpAddress] ON [TrustedLoginIps] ([IpAddress]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    CREATE INDEX [IX_TwoFactorLoginCodes_UserId_ExpiresOnUtc] ON [TwoFactorLoginCodes] ([UserId], [ExpiresOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201072939_AddAdminTwoFactorSecurity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201072939_AddAdminTwoFactorSecurity', N'9.0.0');
END;

COMMIT;
GO

