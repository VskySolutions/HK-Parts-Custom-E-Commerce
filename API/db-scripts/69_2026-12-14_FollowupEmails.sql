/* =====================================================================================
 Followup Emails (PHP Marketing -> Followup Emails) + Manage Email sender fields - migration
 20261214112139_AddFollowupEmails. Safe to re-run.
 Schema : FollowUpRules (created by the PHP data import, script 62) gains StartDateUtc, EndDateUtc, SendHours,
          CopyEmail, DiscountId (coupon promotion, FK Restrict), CouponPrefix; SendAfterDays -> SendDays,
          SendAfterMinutes -> SendMinutes, CancelOnOrder -> CancelOnNewerOrder; TemplateKey becomes required.
          FollowUpLog gains CartId, OrderId, CouponCode; Type becomes required.
          Carts.FollowupRuleId (cart brought back by a rule's email; copied to Orders.FollowUpRuleId at checkout).
          EmailQueue.FromName / BccEmail (per-template sender name, rule copy email).
          ProductReviews.CustomerId nullable (guest reviews from the review email) + ProductReviews.OrderId.
 Data   : imported rules are converted - total minutes -> hours + minutes, PHP template files
          (abandonedCart / followUp / review) -> email template keys (followup.abandoned-cart / followup.order /
          followup.review). The PHP review rule is switched OFF: it never sent on the PHP site.
 The followup.* email templates are added by the API at startup (DefaultEmailTemplates).
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    DROP INDEX [IX_FollowUpLog_RuleId] ON [FollowUpLog];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    EXEC sp_rename N'[FollowUpRules].[SendAfterDays]', N'SendDays', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    EXEC sp_rename N'[FollowUpRules].[SendAfterMinutes]', N'SendMinutes', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    EXEC sp_rename N'[FollowUpRules].[CancelOnOrder]', N'CancelOnNewerOrder', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [SendHours] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    EXEC(N'
    UPDATE [FollowUpRules] SET [SendHours] = [SendMinutes] / 60, [SendMinutes] = [SendMinutes] % 60 WHERE [SendMinutes] >= 60;
    UPDATE [FollowUpRules] SET [Type] = LOWER(LTRIM(RTRIM([Type])));
    UPDATE [FollowUpRules] SET [TemplateKey] = CASE
        WHEN [TemplateKey] = N''abandonedCart'' THEN N''followup.abandoned-cart''
        WHEN [TemplateKey] = N''followUp'' THEN N''followup.order''
        WHEN [TemplateKey] = N''review'' THEN N''followup.review''
        WHEN NULLIF(LTRIM([TemplateKey]), N'''') IS NULL THEN CASE [Type] WHEN N''review'' THEN N''followup.review''
            WHEN N''followup'' THEN N''followup.order'' ELSE N''followup.abandoned-cart'' END
        ELSE [TemplateKey] END;
    UPDATE [FollowUpRules] SET [IsActive] = 0 WHERE [Type] = N''review'';
    UPDATE l SET [Type] = r.[Type] FROM [FollowUpLog] l JOIN [FollowUpRules] r ON r.[Id] = l.[RuleId]
    WHERE l.[Type] IS NULL OR l.[Type] NOT IN (N''abandoned'', N''followup'', N''review'');');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ProductReviews]') AND [c].[name] = N'CustomerId');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ProductReviews] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [ProductReviews] ALTER COLUMN [CustomerId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [ProductReviews] ADD [OrderId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[FollowUpRules]') AND [c].[name] = N'TemplateKey');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [FollowUpRules] DROP CONSTRAINT [' + @var1 + '];');
    EXEC(N'UPDATE [FollowUpRules] SET [TemplateKey] = N'''' WHERE [TemplateKey] IS NULL');
    ALTER TABLE [FollowUpRules] ALTER COLUMN [TemplateKey] nvarchar(200) NOT NULL;
    ALTER TABLE [FollowUpRules] ADD DEFAULT N'' FOR [TemplateKey];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [CopyEmail] nvarchar(255) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [CouponPrefix] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [DiscountId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [EndDateUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD [StartDateUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    DECLARE @var2 sysname;
    SELECT @var2 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[FollowUpLog]') AND [c].[name] = N'Type');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [FollowUpLog] DROP CONSTRAINT [' + @var2 + '];');
    EXEC(N'UPDATE [FollowUpLog] SET [Type] = N'''' WHERE [Type] IS NULL');
    ALTER TABLE [FollowUpLog] ALTER COLUMN [Type] nvarchar(50) NOT NULL;
    ALTER TABLE [FollowUpLog] ADD DEFAULT N'' FOR [Type];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpLog] ADD [CartId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpLog] ADD [CouponCode] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpLog] ADD [OrderId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [EmailQueue] ADD [BccEmail] nvarchar(255) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [EmailQueue] ADD [FromName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [Carts] ADD [FollowupRuleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    CREATE INDEX [IX_FollowUpRules_DiscountId] ON [FollowUpRules] ([DiscountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    CREATE INDEX [IX_FollowUpRules_IsActive] ON [FollowUpRules] ([IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    CREATE INDEX [IX_FollowUpLog_RuleId_CartId] ON [FollowUpLog] ([RuleId], [CartId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    CREATE INDEX [IX_FollowUpLog_RuleId_OrderId] ON [FollowUpLog] ([RuleId], [OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    CREATE INDEX [IX_FollowUpLog_SentOnUtc] ON [FollowUpLog] ([SentOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    ALTER TABLE [FollowUpRules] ADD CONSTRAINT [FK_FollowUpRules_Discounts_DiscountId] FOREIGN KEY ([DiscountId]) REFERENCES [Discounts] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214112139_AddFollowupEmails'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214112139_AddFollowupEmails', N'9.0.0');
END;

COMMIT;
GO

