/* =====================================================================================
 Customer Groups (PHP parity) — migration 20261203134834_AddCustomerGroupDefaultAndOrderGroup.
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — regenerate. Safe to re-run.

 CustomerGroups : IsDefault — PHP default_customer_group: guests and customers without a group are priced,
                  taxed and checked for coupons / payment methods as this group. One default; it can't be deleted.
 Orders         : CustomerGroupId + CustomerGroupName — the buyer's group when the order was placed (PHP
                  ecomm_order.group_id): order list filter/column, order detail, tax refunds.
 Data           : PHP groups General (default) and Wholesale, tax "By State", added only when missing by name;
                  General becomes the default only when no group is the default yet. All 7,077 live PHP customers
                  are in General, so no customer is reassigned.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    ALTER TABLE [Orders] ADD [CustomerGroupId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    ALTER TABLE [Orders] ADD [CustomerGroupName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    ALTER TABLE [CustomerGroups] ADD [IsDefault] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    CREATE INDEX [IX_Orders_CustomerGroupId] ON [Orders] ([CustomerGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    EXEC(N'
    IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [Name] = N''General'' AND [Deleted] = 0)
        INSERT INTO [CustomerGroups] ([Id],[Name],[Description],[PricingRuleType],[DiscountPercent],[IsActive],[IsDefault],[TaxMethod],[DisplayOrder],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
        VALUES (NEWID(), N''General'', N''Default group: guests and customers without a group of their own.'', 0, NULL, 1, 0, 4, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
    IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [Name] = N''Wholesale'' AND [Deleted] = 0)
        INSERT INTO [CustomerGroups] ([Id],[Name],[Description],[PricingRuleType],[DiscountPercent],[IsActive],[IsDefault],[TaxMethod],[DisplayOrder],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
        VALUES (NEWID(), N''Wholesale'', NULL, 0, NULL, 1, 0, 4, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
    IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [IsDefault] = 1 AND [Deleted] = 0)
        UPDATE [CustomerGroups] SET [IsDefault] = 1, [IsActive] = 1, [UpdatedOnUtc] = SYSUTCDATETIME()
        WHERE [Id] = (SELECT TOP 1 [Id] FROM [CustomerGroups] WHERE [Name] = N''General'' AND [Deleted] = 0 ORDER BY [CreatedOnUtc]);
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134834_AddCustomerGroupDefaultAndOrderGroup'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203134834_AddCustomerGroupDefaultAndOrderGroup', N'9.0.0');
END;

COMMIT;
GO

