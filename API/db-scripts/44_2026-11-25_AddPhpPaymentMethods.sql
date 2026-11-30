BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    ALTER TABLE [PaymentRecords] ADD [PoNumber] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    CREATE TABLE [Credentials_Affirm] (
        [Id] uniqueidentifier NOT NULL,
        [PublicKey] nvarchar(200) NULL,
        [PrivateKey] nvarchar(max) NULL,
        [BaseUrl] nvarchar(500) NULL,
        [JsUrl] nvarchar(500) NULL,
        [ConfirmationUrl] nvarchar(500) NULL,
        [CancelUrl] nvarchar(500) NULL,
        [MerchantName] nvarchar(100) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [DisplayName] nvarchar(100) NULL,
        [TransactionType] nvarchar(20) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [MaxOrderAmount] decimal(18,2) NULL,
        [AllowedCustomerGroupIds] nvarchar(2000) NULL,
        [DefaultOrderStatus] nvarchar(20) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Credentials_Affirm] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    CREATE TABLE [Credentials_CardPointe] (
        [Id] uniqueidentifier NOT NULL,
        [ApiUsername] nvarchar(200) NULL,
        [ApiPassword] nvarchar(max) NULL,
        [MerchantId] nvarchar(50) NULL,
        [Site] nvarchar(60) NULL,
        [CustomCss] nvarchar(4000) NULL,
        [LoggingEnabled] bit NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [DisplayName] nvarchar(100) NULL,
        [TransactionType] nvarchar(20) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [MaxOrderAmount] decimal(18,2) NULL,
        [AllowedCustomerGroupIds] nvarchar(2000) NULL,
        [DefaultOrderStatus] nvarchar(20) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Credentials_CardPointe] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    CREATE TABLE [Credentials_FortisPay] (
        [Id] uniqueidentifier NOT NULL,
        [LocationId] nvarchar(100) NULL,
        [DeveloperId] nvarchar(100) NULL,
        [UserId] nvarchar(100) NULL,
        [ApiKey] nvarchar(max) NULL,
        [HashKey] nvarchar(max) NULL,
        [BaseUrl] nvarchar(500) NULL,
        [StylesheetUrl] nvarchar(500) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [DisplayName] nvarchar(100) NULL,
        [TransactionType] nvarchar(20) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [MaxOrderAmount] decimal(18,2) NULL,
        [AllowedCustomerGroupIds] nvarchar(2000) NULL,
        [DefaultOrderStatus] nvarchar(20) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Credentials_FortisPay] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    CREATE TABLE [Credentials_HostedPci] (
        [Id] uniqueidentifier NOT NULL,
        [ApiUser] nvarchar(200) NULL,
        [ApiPassword] nvarchar(max) NULL,
        [BaseUrl] nvarchar(500) NULL,
        [SiteId] nvarchar(100) NULL,
        [Location] nvarchar(100) NULL,
        [PaymentProfile] nvarchar(100) NULL,
        [AcceptedCardTypes] nvarchar(200) NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [DisplayName] nvarchar(100) NULL,
        [TransactionType] nvarchar(20) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [MaxOrderAmount] decimal(18,2) NULL,
        [AllowedCustomerGroupIds] nvarchar(2000) NULL,
        [DefaultOrderStatus] nvarchar(20) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Credentials_HostedPci] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    CREATE TABLE [Credentials_PurchaseOrder] (
        [Id] uniqueidentifier NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        [Active] bit NOT NULL,
        [IsProduction] bit NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [TransactionFeePercent] decimal(5,2) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [DisplayName] nvarchar(100) NULL,
        [TransactionType] nvarchar(20) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [MaxOrderAmount] decimal(18,2) NULL,
        [AllowedCustomerGroupIds] nvarchar(2000) NULL,
        [DefaultOrderStatus] nvarchar(20) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Credentials_PurchaseOrder] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125103205_AddPhpPaymentMethods'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125103205_AddPhpPaymentMethods', N'9.0.0');
END;

COMMIT;
GO

