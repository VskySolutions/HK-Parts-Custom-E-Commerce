/* =====================================================================================
 "Notify Me" (back in stock emails) - migration 20261210095038_AddStockNotificationVariantAndSeen.
 Safe to re-run. Needs script 62 (creates StockNotifications).

 Schema : StockNotifications.ProductVariantId - the chosen variant, null = the product itself.
          StockNotifications.SeenOutOfStock   - the item was out of stock since the sign-up, so the
          customer is emailed when it returns. 0 for imported PHP requests until the job sees it.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210095038_AddStockNotificationVariantAndSeen'
)
BEGIN
    ALTER TABLE [StockNotifications] ADD [ProductVariantId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210095038_AddStockNotificationVariantAndSeen'
)
BEGIN
    ALTER TABLE [StockNotifications] ADD [SeenOutOfStock] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210095038_AddStockNotificationVariantAndSeen'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210095038_AddStockNotificationVariantAndSeen', N'9.0.0');
END;

COMMIT;
GO

