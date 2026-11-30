BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE SEQUENCE [OrderNumberSequence] START WITH 1001 INCREMENT BY 1 NO CYCLE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE TABLE [OrderAttributes] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Type] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_OrderAttributes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE TABLE [OrderAttributeChoices] (
        [Id] uniqueidentifier NOT NULL,
        [OrderAttributeId] uniqueidentifier NOT NULL,
        [Value] nvarchar(255) NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_OrderAttributeChoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderAttributeChoices_OrderAttributes_OrderAttributeId] FOREIGN KEY ([OrderAttributeId]) REFERENCES [OrderAttributes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE TABLE [OrderAttributeValues] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [OrderAttributeId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Value] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_OrderAttributeValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderAttributeValues_OrderAttributes_OrderAttributeId] FOREIGN KEY ([OrderAttributeId]) REFERENCES [OrderAttributes] ([Id]),
        CONSTRAINT [FK_OrderAttributeValues_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE INDEX [IX_OrderAttributeChoices_OrderAttributeId_SortOrder] ON [OrderAttributeChoices] ([OrderAttributeId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderAttributes_Code] ON [OrderAttributes] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE INDEX [IX_OrderAttributeValues_OrderAttributeId] ON [OrderAttributeValues] ([OrderAttributeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderAttributeValues_OrderId_OrderAttributeId] ON [OrderAttributeValues] ([OrderId], [OrderAttributeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127091441_AddOrderSettingsCountriesAttributes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127091441_AddOrderSettingsCountriesAttributes', N'9.0.0');
END;

COMMIT;
GO

