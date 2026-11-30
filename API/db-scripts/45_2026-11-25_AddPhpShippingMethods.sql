BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112343_AddPhpShippingMethods'
)
BEGIN
    ALTER TABLE [ShippingMethods] ADD [TableRateBy] nvarchar(10) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112343_AddPhpShippingMethods'
)
BEGIN
    ALTER TABLE [CouponCodes] ADD [FreeShipping] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112343_AddPhpShippingMethods'
)
BEGIN

    EXEC(N'
    INSERT INTO [ShippingMethods] ([Id], [Name], [MethodType], [TableRateBy], [FlatRatePerItem], [InternationalViaUsps], [IsEnabled], [DisplayOrder], [Deleted], [CreatedOnUtc], [UpdatedOnUtc])
    SELECT NEWID(), v.[Name], v.[MethodType], v.[TableRateBy], 0, 0, v.[IsEnabled], v.[DisplayOrder], 0, SYSUTCDATETIME(), SYSUTCDATETIME()
    FROM (VALUES
        (N''Free Shipping'', 3, NULL, 0, 1),
        (N''Flat Rate'', 0, NULL, 0, 2),
        (N''Table Rate'', 5, N''Weight'', 0, 3),
        (N''In Store Pickup'', 6, NULL, 1, 6)) AS v([Name], [MethodType], [TableRateBy], [IsEnabled], [DisplayOrder])
    WHERE NOT EXISTS (SELECT 1 FROM [ShippingMethods] m WHERE m.[MethodType] = v.[MethodType] AND m.[Deleted] = 0);
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112343_AddPhpShippingMethods'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125112343_AddPhpShippingMethods', N'9.0.0');
END;

COMMIT;
GO

