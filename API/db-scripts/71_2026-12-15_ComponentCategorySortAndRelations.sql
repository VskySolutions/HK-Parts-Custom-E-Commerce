/* =====================================================================================
 Manage Components → Associations (PHP components sort_by_category, category-related, category-sort)
 - migration 20261215115332_AddComponentCategorySortAndRelations. Safe to re-run.
 Schema : CMSComponentEntryComponentCategories.SortInCategory (entry order inside a category, "Sort entries")
          and SortInEntry (category order inside an entry, "Sort categories by entry"); new table
          CMSComponentCategoryRelations (a category's pages / categories / related components' entries).
 Data   : both orders start from the current list order (no visible change).
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    ALTER TABLE [CMSComponentEntryComponentCategories] ADD [SortInCategory] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    ALTER TABLE [CMSComponentEntryComponentCategories] ADD [SortInEntry] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    CREATE TABLE [CMSComponentCategoryRelations] (
        [Id] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [TargetId] uniqueidentifier NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSComponentCategoryRelations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentCategoryRelations_CMSComponentCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [CMSComponentCategories] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentCategoryRelations_CategoryId_Kind_TargetId] ON [CMSComponentCategoryRelations] ([CategoryId], [Kind], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    CREATE INDEX [IX_CMSComponentCategoryRelations_Kind_TargetId] ON [CMSComponentCategoryRelations] ([Kind], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    EXEC(N'
    WITH x AS (
        SELECT l.Id, ROW_NUMBER() OVER (PARTITION BY l.CategoryId ORDER BY e.DisplayOrder, e.Name) - 1 AS rn
        FROM [CMSComponentEntryComponentCategories] l JOIN [CMSComponentEntries] e ON e.Id = l.EntryId
    )
    UPDATE l SET SortInCategory = x.rn FROM [CMSComponentEntryComponentCategories] l JOIN x ON x.Id = l.Id;

    WITH y AS (
        SELECT l.Id, ROW_NUMBER() OVER (PARTITION BY l.EntryId
            ORDER BY CASE WHEN e.CategoryId = l.CategoryId THEN 0 ELSE 1 END, c.DisplayOrder, c.Name) - 1 AS rn
        FROM [CMSComponentEntryComponentCategories] l
        JOIN [CMSComponentEntries] e ON e.Id = l.EntryId
        JOIN [CMSComponentCategories] c ON c.Id = l.CategoryId
        JOIN [CMSComponents] m ON m.Id = e.ComponentId
        WHERE m.SortByCategory = 2
    )
    UPDATE l SET SortInEntry = y.rn FROM [CMSComponentEntryComponentCategories] l JOIN y ON y.Id = l.Id;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215115332_AddComponentCategorySortAndRelations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215115332_AddComponentCategorySortAndRelations', N'9.0.0');
END;

COMMIT;
GO

