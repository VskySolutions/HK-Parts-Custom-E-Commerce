/* =====================================================================================
 CMS Layout (PHP admin "Layout" menu) — migration 20261201105648_AddCmsLayout
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — change the
 entities/configurations, add a migration, and regenerate. Safe to re-run.

 New tables : CMSContentBlocks                  (Blocks — PHP content_blocks)
              CMSMarketingPanels                (Marketing Panels — PHP marketing_panels)
              CMSCtas, CMSCtaPages              (CTAs — PHP marketing_ctas + marketing_ctas_pages)
              CMSComponents, CMSComponentCategories, CMSComponentEntries,
              CMSComponentEntryProducts, CMSComponentEntryCategories, CMSComponentEntryPages
                                                (Media / Features / Testimonials / Product Blocks /
                                                 Category Banners — PHP components + components_entry)
              CMSWidgets, CMSWidgetPages        (Widgets — PHP components_widget + _pages)
              OverlayCampaigns, OverlayCampaignPages, Overlays
                                                (Overlay Manager — PHP overlay_campaigns + overlay)
 Seed data  : the 5 component definitions above (no entries). No PHP content is migrated.
 ===================================================================================== */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponents] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Alias] nvarchar(150) NOT NULL,
        [NameLabel] nvarchar(200) NULL,
        [MenuIcon] nvarchar(100) NULL,
        [FieldsJson] nvarchar(max) NOT NULL,
        [OrderBy] nvarchar(20) NOT NULL,
        [OrderDescending] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSComponents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSContentBlocks] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Alias] nvarchar(150) NOT NULL,
        [Body] nvarchar(max) NULL,
        [ImageMediaId] uniqueidentifier NULL,
        [ImageAlt] nvarchar(300) NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSContentBlocks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSContentBlocks_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSCtas] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Title] nvarchar(300) NULL,
        [Body] nvarchar(max) NULL,
        [Url] nvarchar(1000) NULL,
        [UrlLabel] nvarchar(200) NULL,
        [UrlTarget] nvarchar(20) NULL,
        [ImageMediaId] uniqueidentifier NULL,
        [ImageAlt] nvarchar(300) NULL,
        [Image2MediaId] uniqueidentifier NULL,
        [Image2Alt] nvarchar(300) NULL,
        [CssClass] nvarchar(200) NULL,
        [Location] nvarchar(100) NULL,
        [ActiveAtUtc] datetime2 NULL,
        [ExpireAtUtc] datetime2 NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSCtas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSCtas_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSCtas_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSMarketingPanels] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [CssClass] nvarchar(200) NULL,
        [Caption] nvarchar(max) NULL,
        [Url] nvarchar(1000) NULL,
        [UrlLabel] nvarchar(200) NULL,
        [UrlTarget] nvarchar(20) NULL,
        [ImageMediaId] uniqueidentifier NULL,
        [ImageAlt] nvarchar(300) NULL,
        [Image2MediaId] uniqueidentifier NULL,
        [Image2Alt] nvarchar(300) NULL,
        [VideoUrl] nvarchar(1000) NULL,
        [Embed] nvarchar(max) NULL,
        [UploadMediaId] uniqueidentifier NULL,
        [ActiveAtUtc] datetime2 NULL,
        [ExpireAtUtc] datetime2 NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSMarketingPanels] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSMarketingPanels_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSMarketingPanels_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSMarketingPanels_Media_UploadMediaId] FOREIGN KEY ([UploadMediaId]) REFERENCES [Media] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [OverlayCampaigns] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [CookieLifeDays] int NOT NULL,
        [DelayType] nvarchar(30) NOT NULL,
        [DelaySeconds] int NOT NULL,
        [DelayPageViews] int NOT NULL,
        [Sequence] nvarchar(500) NULL,
        [LoginRequired] bit NOT NULL,
        [Targeting] int NOT NULL,
        [ActiveFlag] nvarchar(200) NULL,
        [UrlWhitelist] nvarchar(max) NULL,
        [UrlBlacklist] nvarchar(max) NULL,
        [ActiveAtUtc] datetime2 NOT NULL,
        [ExpireAtUtc] datetime2 NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_OverlayCampaigns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponentCategories] (
        [Id] uniqueidentifier NOT NULL,
        [ComponentId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Slug] nvarchar(200) NULL,
        [Summary] nvarchar(max) NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSComponentCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentCategories_CMSComponents_ComponentId] FOREIGN KEY ([ComponentId]) REFERENCES [CMSComponents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSWidgets] (
        [Id] uniqueidentifier NOT NULL,
        [ComponentId] uniqueidentifier NULL,
        [Name] nvarchar(200) NOT NULL,
        [Title] nvarchar(300) NULL,
        [Summary] nvarchar(max) NULL,
        [Body] nvarchar(max) NULL,
        [CssClass] nvarchar(200) NULL,
        [Template] nvarchar(150) NULL,
        [FeaturedOnly] bit NOT NULL,
        [ImageMediaId] uniqueidentifier NULL,
        [ImageAlt] nvarchar(300) NULL,
        [Image2MediaId] uniqueidentifier NULL,
        [Image2Alt] nvarchar(300) NULL,
        [Embed] nvarchar(max) NULL,
        [Styles] nvarchar(max) NULL,
        [Scripts] nvarchar(max) NULL,
        [OrderBy] nvarchar(20) NULL,
        [OrderDescending] bit NOT NULL,
        [Limit] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSWidgets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSWidgets_CMSComponents_ComponentId] FOREIGN KEY ([ComponentId]) REFERENCES [CMSComponents] ([Id]),
        CONSTRAINT [FK_CMSWidgets_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSWidgets_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSCtaPages] (
        [Id] uniqueidentifier NOT NULL,
        [CtaId] uniqueidentifier NOT NULL,
        [PageId] uniqueidentifier NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSCtaPages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSCtaPages_CMSCtas_CtaId] FOREIGN KEY ([CtaId]) REFERENCES [CMSCtas] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSCtaPages_CMSPages_PageId] FOREIGN KEY ([PageId]) REFERENCES [CMSPages] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [OverlayCampaignPages] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [PageId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OverlayCampaignPages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OverlayCampaignPages_CMSPages_PageId] FOREIGN KEY ([PageId]) REFERENCES [CMSPages] ([Id]),
        CONSTRAINT [FK_OverlayCampaignPages_OverlayCampaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [OverlayCampaigns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [Overlays] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Template] nvarchar(30) NOT NULL,
        [CloseShow] bit NOT NULL,
        [CloseOffClick] bit NOT NULL,
        [CloseLinkText] nvarchar(200) NULL,
        [Trigger] nvarchar(200) NULL,
        [ScrollTo] nvarchar(50) NULL,
        [ClickTracking] nvarchar(max) NULL,
        [Screens] nvarchar(30) NOT NULL,
        [AgeRestriction] int NULL,
        [BannerHeight] nvarchar(50) NULL,
        [MaskColor] nvarchar(50) NULL,
        [BodyColor] nvarchar(50) NULL,
        [BodyBorder] nvarchar(100) NULL,
        [BodyBorderRadius] nvarchar(50) NULL,
        [BodyMaxWidth] nvarchar(50) NULL,
        [BodyTextColor] nvarchar(50) NULL,
        [BodyHeadersColor] nvarchar(50) NULL,
        [BodyLinkColor] nvarchar(50) NULL,
        [Styles] nvarchar(max) NULL,
        [Url] nvarchar(1000) NULL,
        [CssClass] nvarchar(200) NULL,
        [Body] nvarchar(max) NULL,
        [BackgroundImageMediaId] uniqueidentifier NULL,
        [MainImageMediaId] uniqueidentifier NULL,
        [Views] int NOT NULL,
        [Conversions] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Overlays] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Overlays_Media_BackgroundImageMediaId] FOREIGN KEY ([BackgroundImageMediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_Overlays_Media_MainImageMediaId] FOREIGN KEY ([MainImageMediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_Overlays_OverlayCampaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [OverlayCampaigns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponentEntries] (
        [Id] uniqueidentifier NOT NULL,
        [ComponentId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NULL,
        [Name] nvarchar(300) NOT NULL,
        [Slug] nvarchar(300) NULL,
        [Subtitle] nvarchar(500) NULL,
        [Date] datetime2 NULL,
        [Date2] datetime2 NULL,
        [VideoUrl] nvarchar(1000) NULL,
        [ImageMediaId] uniqueidentifier NULL,
        [ImageAlt] nvarchar(300) NULL,
        [Image2MediaId] uniqueidentifier NULL,
        [Image2Alt] nvarchar(300) NULL,
        [Url] nvarchar(1000) NULL,
        [UrlLabel] nvarchar(200) NULL,
        [UrlTarget] nvarchar(20) NULL,
        [DocumentMediaId] uniqueidentifier NULL,
        [Summary] nvarchar(max) NULL,
        [Body] nvarchar(max) NULL,
        [Email] nvarchar(256) NULL,
        [Phone] nvarchar(50) NULL,
        [AltYn] bit NOT NULL,
        [Alt1] nvarchar(500) NULL,
        [Alt2] nvarchar(500) NULL,
        [Alt3] nvarchar(500) NULL,
        [Alt4] nvarchar(500) NULL,
        [Tags] nvarchar(1000) NULL,
        [IsFeatured] bit NOT NULL,
        [ActiveAtUtc] datetime2 NULL,
        [ExpireAtUtc] datetime2 NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSComponentEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntries_CMSComponentCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [CMSComponentCategories] ([Id]),
        CONSTRAINT [FK_CMSComponentEntries_CMSComponents_ComponentId] FOREIGN KEY ([ComponentId]) REFERENCES [CMSComponents] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSComponentEntries_Media_DocumentMediaId] FOREIGN KEY ([DocumentMediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSComponentEntries_Media_Image2MediaId] FOREIGN KEY ([Image2MediaId]) REFERENCES [Media] ([Id]),
        CONSTRAINT [FK_CMSComponentEntries_Media_ImageMediaId] FOREIGN KEY ([ImageMediaId]) REFERENCES [Media] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSWidgetPages] (
        [Id] uniqueidentifier NOT NULL,
        [WidgetId] uniqueidentifier NOT NULL,
        [PageId] uniqueidentifier NOT NULL,
        [Heading] nvarchar(300) NULL,
        [Summary] nvarchar(max) NULL,
        [CssClass] nvarchar(200) NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSWidgetPages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSWidgetPages_CMSPages_PageId] FOREIGN KEY ([PageId]) REFERENCES [CMSPages] ([Id]),
        CONSTRAINT [FK_CMSWidgetPages_CMSWidgets_WidgetId] FOREIGN KEY ([WidgetId]) REFERENCES [CMSWidgets] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponentEntryCategories] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CMSComponentEntryCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntryCategories_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSComponentEntryCategories_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponentEntryPages] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [PageId] uniqueidentifier NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSComponentEntryPages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntryPages_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSComponentEntryPages_CMSPages_PageId] FOREIGN KEY ([PageId]) REFERENCES [CMSPages] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE TABLE [CMSComponentEntryProducts] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CMSComponentEntryProducts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntryProducts_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CMSComponentEntryProducts_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentCategories_ComponentId_DisplayOrder] ON [CMSComponentCategories] ([ComponentId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_CategoryId] ON [CMSComponentEntries] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_ComponentId_DisplayOrder] ON [CMSComponentEntries] ([ComponentId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_DocumentMediaId] ON [CMSComponentEntries] ([DocumentMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_Image2MediaId] ON [CMSComponentEntries] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntries_ImageMediaId] ON [CMSComponentEntries] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntryCategories_CategoryId] ON [CMSComponentEntryCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentEntryCategories_EntryId_CategoryId] ON [CMSComponentEntryCategories] ([EntryId], [CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentEntryPages_EntryId_PageId] ON [CMSComponentEntryPages] ([EntryId], [PageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntryPages_PageId_DisplayOrder] ON [CMSComponentEntryPages] ([PageId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentEntryProducts_EntryId_ProductId] ON [CMSComponentEntryProducts] ([EntryId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntryProducts_ProductId] ON [CMSComponentEntryProducts] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CMSComponents_Alias] ON [CMSComponents] ([Alias]) WHERE [Deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CMSContentBlocks_Alias] ON [CMSContentBlocks] ([Alias]) WHERE [Deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSContentBlocks_ImageMediaId] ON [CMSContentBlocks] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSCtaPages_CtaId_PageId] ON [CMSCtaPages] ([CtaId], [PageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSCtaPages_PageId_DisplayOrder] ON [CMSCtaPages] ([PageId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSCtas_DisplayOrder] ON [CMSCtas] ([DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSCtas_Image2MediaId] ON [CMSCtas] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSCtas_ImageMediaId] ON [CMSCtas] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSMarketingPanels_DisplayOrder] ON [CMSMarketingPanels] ([DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSMarketingPanels_Image2MediaId] ON [CMSMarketingPanels] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSMarketingPanels_ImageMediaId] ON [CMSMarketingPanels] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSMarketingPanels_UploadMediaId] ON [CMSMarketingPanels] ([UploadMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSWidgetPages_PageId_DisplayOrder] ON [CMSWidgetPages] ([PageId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSWidgetPages_WidgetId_PageId] ON [CMSWidgetPages] ([WidgetId], [PageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSWidgets_ComponentId] ON [CMSWidgets] ([ComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSWidgets_DisplayOrder] ON [CMSWidgets] ([DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSWidgets_Image2MediaId] ON [CMSWidgets] ([Image2MediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_CMSWidgets_ImageMediaId] ON [CMSWidgets] ([ImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OverlayCampaignPages_CampaignId_PageId] ON [OverlayCampaignPages] ([CampaignId], [PageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_OverlayCampaignPages_PageId] ON [OverlayCampaignPages] ([PageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_OverlayCampaigns_IsActive_ActiveAtUtc] ON [OverlayCampaigns] ([IsActive], [ActiveAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_Overlays_BackgroundImageMediaId] ON [Overlays] ([BackgroundImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_Overlays_CampaignId] ON [Overlays] ([CampaignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    CREATE INDEX [IX_Overlays_MainImageMediaId] ON [Overlays] ([MainImageMediaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'media' AND [Deleted] = 0)
    INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f6c1a10-5b1e-4c1e-9a01-000000000001', N'Media', N'media', N'Title', N'o_perm_media', N'[{"key":"slug","enabled":true,"label":"URL slug"},{"key":"date","enabled":true,"label":"Date"},{"key":"category","enabled":true,"label":"Category"},{"key":"summary","enabled":true,"label":"Summary"},{"key":"body","enabled":true,"label":"Detail"},{"key":"image","enabled":true,"label":"Image"},{"key":"video","enabled":true,"label":"Video URL"},{"key":"url","enabled":true,"label":"Link URL"},{"key":"document","enabled":true,"label":"Document"},{"key":"tags","enabled":true,"label":"Tags"},{"key":"featured","enabled":true,"label":"Featured"}]', N'date', 1, 0, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'features' AND [Deleted] = 0)
    INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f6c1a10-5b1e-4c1e-9a01-000000000002', N'Features', N'features', N'Feature', N'o_push_pin', N'[{"key":"summary","enabled":true,"label":"Summary"},{"key":"image","enabled":true,"label":"Image"},{"key":"alt1","enabled":true,"label":"Icon class","help":"Font Awesome class shown beside the feature, e.g. fa-truck"},{"key":"url","enabled":true,"label":"Link URL"}]', N'sort', 0, 1, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'testimonials' AND [Deleted] = 0)
    INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f6c1a10-5b1e-4c1e-9a01-000000000003', N'Testimonials', N'testimonials', N'Customer name', N'o_chat', N'[{"key":"subtitle","enabled":true,"label":"Location / company"},{"key":"date","enabled":true,"label":"Date"},{"key":"body","enabled":true,"label":"Testimonial"},{"key":"image","enabled":true,"label":"Photo"},{"key":"featured","enabled":true,"label":"Featured"}]', N'sort', 0, 2, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'product-blocks' AND [Deleted] = 0)
    INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f6c1a10-5b1e-4c1e-9a01-000000000004', N'Product Blocks', N'product-blocks', N'Block name', N'o_sell', N'[{"key":"subtitle","enabled":true,"label":"Heading","help":"Shown above the products on the page"},{"key":"summary","enabled":true,"label":"Summary"},{"key":"products","enabled":true,"label":"Products"},{"key":"pages","enabled":true,"label":"Pages","help":"CMS pages this block of products appears on"}]', N'sort', 0, 3, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'category-banners' AND [Deleted] = 0)
    INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES ('3f6c1a10-5b1e-4c1e-9a01-000000000005', N'Category Banners', N'category-banners', N'Banner name', N'o_bookmark_border', N'[{"key":"summary","enabled":true,"label":"Caption"},{"key":"image","enabled":true,"label":"Banner image"},{"key":"image2","enabled":true,"label":"Mobile image"},{"key":"url","enabled":true,"label":"Link URL"},{"key":"productCategories","enabled":true,"label":"Show on categories"}]', N'sort', 0, 4, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201105648_AddCmsLayout'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201105648_AddCmsLayout', N'9.0.0');
END;

COMMIT;
GO

