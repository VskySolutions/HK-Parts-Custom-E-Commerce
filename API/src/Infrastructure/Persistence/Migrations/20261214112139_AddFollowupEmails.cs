using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Followup Emails (PHP Marketing → Followup Emails) on the tables the PHP data import created: FollowUpRules gains
    /// dates, days/hours/minutes, copy email and a coupon promotion; FollowUpLog gains cart / order / coupon; Carts get
    /// the rule that brought them back. Imported rows are converted (PHP template names → email template keys, total
    /// minutes → hours + minutes). EmailQueue gets a sender name and BCC; ProductReviews get the order and allow guests.
    /// </summary>
    public partial class AddFollowupEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FollowUpLog_RuleId",
                table: "FollowUpLog");

            migrationBuilder.RenameColumn(
                name: "SendAfterDays",
                table: "FollowUpRules",
                newName: "SendDays");

            migrationBuilder.RenameColumn(
                name: "SendAfterMinutes",
                table: "FollowUpRules",
                newName: "SendMinutes");

            migrationBuilder.RenameColumn(
                name: "CancelOnOrder",
                table: "FollowUpRules",
                newName: "CancelOnNewerOrder");

            migrationBuilder.AddColumn<int>(
                name: "SendHours",
                table: "FollowUpRules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // The import stored hours * 60 + minutes in SendAfterMinutes; PHP's template file names become template keys.
            // PHP's review rule never sent (its 8-day delay was outside its 36-hour look-back), so it starts switched off.
            // EXEC: the idempotent script runs this in the same batch that adds SendHours.
            migrationBuilder.Sql(@"EXEC(N'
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
WHERE l.[Type] IS NULL OR l.[Type] NOT IN (N''abandoned'', N''followup'', N''review'');');");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                table: "ProductReviews",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "OrderId",
                table: "ProductReviews",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TemplateKey",
                table: "FollowUpRules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CopyEmail",
                table: "FollowUpRules",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CouponPrefix",
                table: "FollowUpRules",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DiscountId",
                table: "FollowUpRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDateUtc",
                table: "FollowUpRules",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartDateUtc",
                table: "FollowUpRules",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "FollowUpLog",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CartId",
                table: "FollowUpLog",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CouponCode",
                table: "FollowUpLog",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrderId",
                table: "FollowUpLog",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BccEmail",
                table: "EmailQueue",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FromName",
                table: "EmailQueue",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FollowupRuleId",
                table: "Carts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpRules_DiscountId",
                table: "FollowUpRules",
                column: "DiscountId");

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpRules_IsActive",
                table: "FollowUpRules",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_RuleId_CartId",
                table: "FollowUpLog",
                columns: new[] { "RuleId", "CartId" });

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_RuleId_OrderId",
                table: "FollowUpLog",
                columns: new[] { "RuleId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_SentOnUtc",
                table: "FollowUpLog",
                column: "SentOnUtc");

            migrationBuilder.AddForeignKey(
                name: "FK_FollowUpRules_Discounts_DiscountId",
                table: "FollowUpRules",
                column: "DiscountId",
                principalTable: "Discounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FollowUpRules_Discounts_DiscountId",
                table: "FollowUpRules");

            migrationBuilder.DropIndex(name: "IX_FollowUpRules_DiscountId", table: "FollowUpRules");
            migrationBuilder.DropIndex(name: "IX_FollowUpRules_IsActive", table: "FollowUpRules");
            migrationBuilder.DropIndex(name: "IX_FollowUpLog_RuleId_CartId", table: "FollowUpLog");
            migrationBuilder.DropIndex(name: "IX_FollowUpLog_RuleId_OrderId", table: "FollowUpLog");
            migrationBuilder.DropIndex(name: "IX_FollowUpLog_SentOnUtc", table: "FollowUpLog");

            migrationBuilder.DropColumn(name: "OrderId", table: "ProductReviews");
            migrationBuilder.DropColumn(name: "CopyEmail", table: "FollowUpRules");
            migrationBuilder.DropColumn(name: "CouponPrefix", table: "FollowUpRules");
            migrationBuilder.DropColumn(name: "DiscountId", table: "FollowUpRules");
            migrationBuilder.DropColumn(name: "EndDateUtc", table: "FollowUpRules");
            migrationBuilder.DropColumn(name: "StartDateUtc", table: "FollowUpRules");
            migrationBuilder.DropColumn(name: "CartId", table: "FollowUpLog");
            migrationBuilder.DropColumn(name: "CouponCode", table: "FollowUpLog");
            migrationBuilder.DropColumn(name: "OrderId", table: "FollowUpLog");
            migrationBuilder.DropColumn(name: "BccEmail", table: "EmailQueue");
            migrationBuilder.DropColumn(name: "FromName", table: "EmailQueue");
            migrationBuilder.DropColumn(name: "FollowupRuleId", table: "Carts");

            migrationBuilder.Sql("EXEC(N'UPDATE [FollowUpRules] SET [SendMinutes] = [SendHours] * 60 + [SendMinutes];');");
            migrationBuilder.DropColumn(name: "SendHours", table: "FollowUpRules");

            migrationBuilder.RenameColumn(name: "SendMinutes", table: "FollowUpRules", newName: "SendAfterMinutes");
            migrationBuilder.RenameColumn(name: "SendDays", table: "FollowUpRules", newName: "SendAfterDays");
            migrationBuilder.RenameColumn(name: "CancelOnNewerOrder", table: "FollowUpRules", newName: "CancelOnOrder");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                table: "ProductReviews",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TemplateKey",
                table: "FollowUpRules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "FollowUpLog",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_RuleId",
                table: "FollowUpLog",
                column: "RuleId");
        }
    }
}
