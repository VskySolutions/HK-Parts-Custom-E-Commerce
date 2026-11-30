-- 43  2026-11-25  AddOrderRefundedStatus
-- OrderLineItems.RefundedOnUtc (a line is refunded only once) and the Refunded (14) order status for orders already
-- refunded in full, with a history row. Run after 42. Idempotent; the app applies the same migration at startup.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125070817_AddOrderRefundedStatus'
)
BEGIN
    ALTER TABLE [OrderLineItems] ADD [RefundedOnUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125070817_AddOrderRefundedStatus'
)
BEGIN

    EXEC(N'
    DECLARE @refunded TABLE (Id uniqueidentifier, OldStatus int);
    UPDATE o SET o.[Status] = 14
    OUTPUT inserted.Id, deleted.[Status] INTO @refunded
    FROM [Orders] o
    WHERE o.[Status] NOT IN (8, 12, 14)
      AND (o.[PaymentStatus] = 4
           OR (o.[PaymentStatus] = 6 AND EXISTS (SELECT 1 FROM [PaymentRecords] v WHERE v.[OrderId] = o.[Id] AND v.[RefundedAmount] > 0)))
      AND NOT EXISTS (SELECT 1 FROM [PaymentRecords] p WHERE p.[OrderId] = o.[Id] AND p.[Status] IN (2, 5) AND p.[Amount] > p.[RefundedAmount]);
    INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [FromStatus], [ToStatus], [ChangedOnUtc], [Note])
    SELECT NEWID(), Id, OldStatus, 14, SYSUTCDATETIME(), N''Payment was refunded in full; status set by upgrade.'' FROM @refunded;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125070817_AddOrderRefundedStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125070817_AddOrderRefundedStatus', N'9.0.0');
END;

COMMIT;
GO

