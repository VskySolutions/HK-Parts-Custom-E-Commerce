/* =====================================================================================
 Promotions (PHP coupons) — migration 20261130104537_AddPromotionCouponConditions
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 Discounts             : Description, UsesPerCustomer, ApplyToShipping
 New tables            : DiscountCustomerGroups, DiscountCategories, DiscountManufacturers,
                         DiscountProducts (PHP "Coupon Conditions"),
                         CouponRedemptions (PHP ecomm_coupon_customer: per-customer use log)
 ===================================================================================== */

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    ALTER TABLE [Discounts] ADD [ApplyToShipping] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    ALTER TABLE [Discounts] ADD [Description] nvarchar(4000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    ALTER TABLE [Discounts] ADD [UsesPerCustomer] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE TABLE [CouponRedemptions] (
        [Id] uniqueidentifier NOT NULL,
        [DiscountId] uniqueidentifier NOT NULL,
        [CouponCodeId] uniqueidentifier NULL,
        [OrderId] uniqueidentifier NULL,
        [CustomerId] uniqueidentifier NULL,
        [Email] nvarchar(256) NULL,
        [RedeemedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CouponRedemptions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE TABLE [DiscountCategories] (
        [DiscountId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DiscountCategories] PRIMARY KEY ([DiscountId], [CategoryId]),
        CONSTRAINT [FK_DiscountCategories_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]),
        CONSTRAINT [FK_DiscountCategories_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE TABLE [DiscountCustomerGroups] (
        [DiscountId] uniqueidentifier NOT NULL,
        [CustomerGroupId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DiscountCustomerGroups] PRIMARY KEY ([DiscountId], [CustomerGroupId]),
        CONSTRAINT [FK_DiscountCustomerGroups_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE TABLE [DiscountManufacturers] (
        [DiscountId] uniqueidentifier NOT NULL,
        [ManufacturerId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DiscountManufacturers] PRIMARY KEY ([DiscountId], [ManufacturerId]),
        CONSTRAINT [FK_DiscountManufacturers_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DiscountManufacturers_Manufacturers_ManufacturerId] FOREIGN KEY ([ManufacturerId]) REFERENCES [Manufacturers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE TABLE [DiscountProducts] (
        [DiscountId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DiscountProducts] PRIMARY KEY ([DiscountId], [ProductId]),
        CONSTRAINT [FK_DiscountProducts_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DiscountProducts_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_CouponRedemptions_DiscountId_CustomerId] ON [CouponRedemptions] ([DiscountId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_CouponRedemptions_DiscountId_Email] ON [CouponRedemptions] ([DiscountId], [Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_CouponRedemptions_OrderId] ON [CouponRedemptions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_DiscountCategories_CategoryId] ON [DiscountCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_DiscountManufacturers_ManufacturerId] ON [DiscountManufacturers] ([ManufacturerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    CREATE INDEX [IX_DiscountProducts_ProductId] ON [DiscountProducts] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130104537_AddPromotionCouponConditions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130104537_AddPromotionCouponConditions', N'9.0.0');
END;

COMMIT;
GO

