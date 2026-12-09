/* =====================================================================================
 Media → Catalog Assn. → Categories — migration 20261204090000_EnableMediaProductCategories.
 Safe to re-run.

 Data : PHP Media has a Catalog Assn. tab with Categories and Products sub-tabs. Migration
        AddComponentEntryPhpParity (script 56) was meant to switch Media's "productCategories" field on,
        but skipped Media wherever its FieldsJson already had a summaryHeading key, so the Categories
        sub-tab never appeared. This turns the field on (or adds it when missing).
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204090000_EnableMediaProductCategories'
)
BEGIN
    UPDATE [CMSComponents]
    SET [FieldsJson] = REPLACE([FieldsJson], N'{"key":"productCategories","enabled":false', N'{"key":"productCategories","enabled":true'),
        [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'media' AND [Deleted] = 0
      AND [FieldsJson] LIKE N'%{"key":"productCategories","enabled":false%';

    UPDATE [CMSComponents]
    SET [FieldsJson] = LEFT([FieldsJson], LEN([FieldsJson]) - 1)
            + CASE WHEN LEN([FieldsJson]) > 2 THEN N',' ELSE N'' END
            + N'{"key":"productCategories","enabled":true,"label":"Product Categories"}]',
        [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N'media' AND [Deleted] = 0
      AND RIGHT(RTRIM([FieldsJson]), 1) = N']'
      AND [FieldsJson] NOT LIKE N'%"productCategories"%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204090000_EnableMediaProductCategories'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204090000_EnableMediaProductCategories', N'9.0.0');
END;

COMMIT;
GO
