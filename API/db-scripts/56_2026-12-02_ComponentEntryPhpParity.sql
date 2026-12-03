/* =====================================================================================
 Layout components (PHP parity, part 3) — migration 20261202134544_AddComponentEntryPhpParity.
 GENERATED with `dotnet ef migrations script --idempotent`. Do not hand-edit — regenerate. Safe to re-run.

 New columns: CMSComponentEntries.Alias / H1Tag / SummaryHeading / BodyHeading (PHP alias, h1_tag,
              summary_heading, body_heading).
 New tables : CMSComponentEntryComponentCategories (entry ↔ component category, many per entry),
              CMSComponentComments (PHP components_comments).
 Data       : existing entry categories copied into the link table; PHP aliases for the Media /
              Features / Testimonials entries; Media in Blog + Product Information as in PHP; component
              switches (Media SEO tab, comments, headings, catalog assn.; Features summary heading;
              Testimonials "Testimonial Heading"). Every data statement is idempotent.
 ===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [Alias] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [BodyHeading] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [H1Tag] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    ALTER TABLE [CMSComponentEntries] ADD [SummaryHeading] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE TABLE [CMSComponentComments] (
        [Id] uniqueidentifier NOT NULL,
        [ComponentId] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [Author] nvarchar(200) NOT NULL,
        [Comment] nvarchar(max) NOT NULL,
        [IsApproved] bit NOT NULL,
        [ReplyToId] uniqueidentifier NULL,
        [IsAdminReply] bit NOT NULL,
        [IpAddress] nvarchar(64) NULL,
        [Deleted] bit NOT NULL,
        [DeletedOnUtc] datetime2 NULL,
        [CreatedById] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        [UpdatedOnUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CMSComponentComments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentComments_CMSComponentComments_ReplyToId] FOREIGN KEY ([ReplyToId]) REFERENCES [CMSComponentComments] ([Id]),
        CONSTRAINT [FK_CMSComponentComments_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE TABLE [CMSComponentEntryComponentCategories] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CMSComponentEntryComponentCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CMSComponentEntryComponentCategories_CMSComponentCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [CMSComponentCategories] ([Id]),
        CONSTRAINT [FK_CMSComponentEntryComponentCategories_CMSComponentEntries_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [CMSComponentEntries] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE INDEX [IX_CMSComponentComments_ComponentId_IsApproved] ON [CMSComponentComments] ([ComponentId], [IsApproved]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE INDEX [IX_CMSComponentComments_EntryId_IsApproved] ON [CMSComponentComments] ([EntryId], [IsApproved]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE INDEX [IX_CMSComponentComments_ReplyToId] ON [CMSComponentComments] ([ReplyToId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE INDEX [IX_CMSComponentEntryComponentCategories_CategoryId] ON [CMSComponentEntryComponentCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CMSComponentEntryComponentCategories_EntryId_CategoryId] ON [CMSComponentEntryComponentCategories] ([EntryId], [CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    EXEC(N'INSERT INTO [CMSComponentEntryComponentCategories] ([Id],[EntryId],[CategoryId])
    SELECT NEWID(), e.[Id], e.[CategoryId] FROM [CMSComponentEntries] e
    WHERE e.[CategoryId] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [CMSComponentEntryComponentCategories] x WHERE x.[EntryId] = e.[Id] AND x.[CategoryId] = e.[CategoryId]);');

    EXEC(N'IF EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = ''c5df4436-7374-4357-a510-91cfa28ee682'') AND EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'')
       AND NOT EXISTS (SELECT 1 FROM [CMSComponentEntryComponentCategories] WHERE [EntryId] = ''c5df4436-7374-4357-a510-91cfa28ee682'' AND [CategoryId] = ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'')
    INSERT INTO [CMSComponentEntryComponentCategories] ([Id],[EntryId],[CategoryId]) VALUES (NEWID(), ''c5df4436-7374-4357-a510-91cfa28ee682'', ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'');');

    EXEC(N'IF EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = ''c5df4436-7374-4357-a510-91cfa28ee682'') AND EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = ''2031ca58-ad0f-4152-ab09-cb9e2798a173'')
       AND NOT EXISTS (SELECT 1 FROM [CMSComponentEntryComponentCategories] WHERE [EntryId] = ''c5df4436-7374-4357-a510-91cfa28ee682'' AND [CategoryId] = ''2031ca58-ad0f-4152-ab09-cb9e2798a173'')
    INSERT INTO [CMSComponentEntryComponentCategories] ([Id],[EntryId],[CategoryId]) VALUES (NEWID(), ''c5df4436-7374-4357-a510-91cfa28ee682'', ''2031ca58-ad0f-4152-ab09-cb9e2798a173'');');

    EXEC(N'IF EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'') AND EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'')
       AND NOT EXISTS (SELECT 1 FROM [CMSComponentEntryComponentCategories] WHERE [EntryId] = ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'' AND [CategoryId] = ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'')
    INSERT INTO [CMSComponentEntryComponentCategories] ([Id],[EntryId],[CategoryId]) VALUES (NEWID(), ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'', ''7ba8cbee-95c3-4a5f-a2ea-66fdbd984f6a'');');

    EXEC(N'IF EXISTS (SELECT 1 FROM [CMSComponentEntries] WHERE [Id] = ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'') AND EXISTS (SELECT 1 FROM [CMSComponentCategories] WHERE [Id] = ''2031ca58-ad0f-4152-ab09-cb9e2798a173'')
       AND NOT EXISTS (SELECT 1 FROM [CMSComponentEntryComponentCategories] WHERE [EntryId] = ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'' AND [CategoryId] = ''2031ca58-ad0f-4152-ab09-cb9e2798a173'')
    INSERT INTO [CMSComponentEntryComponentCategories] ([Id],[EntryId],[CategoryId]) VALUES (NEWID(), ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'', ''2031ca58-ad0f-4152-ab09-cb9e2798a173'');');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''fast-local-ffl-dealer-lookup'' WHERE [Id] = ''032a9816-1722-47cd-a242-cfe2aa32480c'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''safe--secure-checkout-process'' WHERE [Id] = ''3a1ce00d-d9dc-4187-ace5-6578261a2295'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''shipping'' WHERE [Id] = ''d957cacc-a8f0-4b3d-a8c9-d73e0e0c4d73'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''dedicated-customer-support'' WHERE [Id] = ''e0f1301c-166a-44dc-a9df-04e1c769d31c'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''william-k'' WHERE [Id] = ''16cafdfb-304f-4bcd-a26f-dc2ccfc529d1'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''vp9-update-'' WHERE [Id] = ''c5df4436-7374-4357-a510-91cfa28ee682'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''st-firearms-training'' WHERE [Id] = ''d10518ed-ec69-4545-afd1-d2c3aa8d9496'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''heckler--koch-pistol-parts'' WHERE [Id] = ''ee2de6b0-fee9-4798-a316-55a61ce828c6'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''george-y'' WHERE [Id] = ''e6455f38-4fe9-438d-a949-590a4cfa84ab'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''james-m'' WHERE [Id] = ''5b2b6ec0-8d63-4de8-a41e-0ddc5774f1d1'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''ben-s'' WHERE [Id] = ''a3a52f43-18f7-42d4-a2bd-8fd033dc5b53'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''paul-k'' WHERE [Id] = ''6cb0b27d-4d94-4bd1-ab22-bd2bb920b5c8'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''curiorifleman'' WHERE [Id] = ''3ae49832-b584-4457-a947-acffa36842f1'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = N''theo-h'' WHERE [Id] = ''14ae9853-f28f-4b25-abc5-92378b4e5c52'' AND [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponentEntries] SET [Alias] = LEFT(LOWER(REPLACE(LTRIM(RTRIM([Name])), N'' '', N''-'')), 300) WHERE [Alias] IS NULL;');

    EXEC(N'UPDATE [CMSComponents] SET [FieldsJson] = REPLACE(REPLACE([FieldsJson], N''"label":"URL slug"'', N''"label":"Page URL"''), N''{"key":"category","enabled":true,"label":"Category"}'', N''{"key":"category","enabled":true,"label":"Categories"}'')
    WHERE [Alias] = N''media'' AND [Deleted] = 0;');

    EXEC(N'UPDATE [CMSComponents] SET [FieldsJson] = LEFT([FieldsJson], LEN([FieldsJson]) - 1) + CASE WHEN LEN([FieldsJson]) > 2 THEN N'','' ELSE N'''' END + N''{"key":"summaryHeading","enabled":true,"label":"Listing Summary Heading"},{"key":"bodyHeading","enabled":true,"label":"Article Details Heading"},{"key":"seo","enabled":true,"label":"SEO tab"},{"key":"comments","enabled":true,"label":"Comments"},{"key":"productCategories","enabled":true,"label":"Product Categories"}]'', [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N''media'' AND [Deleted] = 0 AND RIGHT(RTRIM([FieldsJson]), 1) = N'']'' AND [FieldsJson] NOT LIKE N''%"summaryHeading"%'';');

    EXEC(N'UPDATE [CMSComponents] SET [FieldsJson] = LEFT([FieldsJson], LEN([FieldsJson]) - 1) + CASE WHEN LEN([FieldsJson]) > 2 THEN N'','' ELSE N'''' END + N''{"key":"summaryHeading","enabled":true,"label":"Summary Heading"}]'', [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N''features'' AND [Deleted] = 0 AND RIGHT(RTRIM([FieldsJson]), 1) = N'']'' AND [FieldsJson] NOT LIKE N''%"summaryHeading"%'';');

    EXEC(N'UPDATE [CMSComponents] SET [FieldsJson] = LEFT([FieldsJson], LEN([FieldsJson]) - 1) + CASE WHEN LEN([FieldsJson]) > 2 THEN N'','' ELSE N'''' END + N''{"key":"bodyHeading","enabled":true,"label":"Testimonial Heading"}]'', [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Alias] = N''testimonials'' AND [Deleted] = 0 AND RIGHT(RTRIM([FieldsJson]), 1) = N'']'' AND [FieldsJson] NOT LIKE N''%"bodyHeading"%'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202134544_AddComponentEntryPhpParity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202134544_AddComponentEntryPhpParity', N'9.0.0');
END;

COMMIT;
GO

