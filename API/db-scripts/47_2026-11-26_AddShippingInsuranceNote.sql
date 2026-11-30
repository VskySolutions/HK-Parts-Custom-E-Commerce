BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126130727_AddShippingInsuranceNote'
)
BEGIN
    ALTER TABLE [ShippingRuleSettings] ADD [InsuranceNote] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126130727_AddShippingInsuranceNote'
)
BEGIN
    ALTER TABLE [ShippingRuleSettings] ADD [InsuranceScheduleHtml] nvarchar(4000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126130727_AddShippingInsuranceNote'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126130727_AddShippingInsuranceNote', N'9.0.0');
END;

COMMIT;
GO

