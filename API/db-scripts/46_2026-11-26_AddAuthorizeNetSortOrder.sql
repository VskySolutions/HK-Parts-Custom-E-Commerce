BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126070517_AddAuthorizeNetSortOrder'
)
BEGIN
    ALTER TABLE [Credentials_AuthorizeNet] ADD [SortOrder] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126070517_AddAuthorizeNetSortOrder'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126070517_AddAuthorizeNetSortOrder', N'9.0.0');
END;

COMMIT;
GO

