using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerGroupDefaultAndOrderGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CustomerGroupId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerGroupName",
                table: "Orders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "CustomerGroups",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerGroupId",
                table: "Orders",
                column: "CustomerGroupId");

            // PHP ecomm_customer_group: General (id 1, the default: guests and every live customer) and Wholesale, both
            // tax_method "state" (TaxProviderType.ByState = 4). Inserted only when no group of that name exists; General
            // becomes the default only when no group is the default yet. EXEC so the idempotent script can reference
            // the IsDefault column this migration adds.
            migrationBuilder.Sql(@"EXEC(N'
IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [Name] = N''General'' AND [Deleted] = 0)
    INSERT INTO [CustomerGroups] ([Id],[Name],[Description],[PricingRuleType],[DiscountPercent],[IsActive],[IsDefault],[TaxMethod],[DisplayOrder],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), N''General'', N''Default group: guests and customers without a group of their own.'', 0, NULL, 1, 0, 4, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [Name] = N''Wholesale'' AND [Deleted] = 0)
    INSERT INTO [CustomerGroups] ([Id],[Name],[Description],[PricingRuleType],[DiscountPercent],[IsActive],[IsDefault],[TaxMethod],[DisplayOrder],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
    VALUES (NEWID(), N''Wholesale'', NULL, 0, NULL, 1, 0, 4, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM [CustomerGroups] WHERE [IsDefault] = 1 AND [Deleted] = 0)
    UPDATE [CustomerGroups] SET [IsDefault] = 1, [IsActive] = 1, [UpdatedOnUtc] = SYSUTCDATETIME()
    WHERE [Id] = (SELECT TOP 1 [Id] FROM [CustomerGroups] WHERE [Name] = N''General'' AND [Deleted] = 0 ORDER BY [CreatedOnUtc]);
');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_CustomerGroupId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CustomerGroupId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CustomerGroupName",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "CustomerGroups");
        }
    }
}
