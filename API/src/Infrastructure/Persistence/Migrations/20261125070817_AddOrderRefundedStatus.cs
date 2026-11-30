using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderRefundedStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RefundedOnUtc",
                table: "OrderLineItems",
                type: "datetime2",
                nullable: true);

            // Orders already refunded in full get the new Refunded (14) status; cancelled ones (8) stay cancelled.
            // Statuses: payment Refunded 4 / Voided 6; captured money left = 2 / 5.
            migrationBuilder.Sql(@"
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
');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RefundedOnUtc",
                table: "OrderLineItems");
        }
    }
}
