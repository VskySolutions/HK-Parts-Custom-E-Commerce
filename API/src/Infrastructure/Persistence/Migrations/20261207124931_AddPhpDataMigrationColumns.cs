using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPhpDataMigrationColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowPromotion",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Reply",
                table: "ProductReviews",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "OrderId",
                table: "PaymentRecords",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "CartReference",
                table: "PaymentRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerIp",
                table: "PaymentRecords",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailzGroupId",
                table: "Overlays",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailzListId",
                table: "Overlays",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailzSaveTo",
                table: "Overlays",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CustomerNotified",
                table: "OrderStatusHistory",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CheckoutMethod",
                table: "Orders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditTotal",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "CustomerIp",
                table: "Orders",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FollowUpRuleId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referer",
                table: "Orders",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SiteDomain",
                table: "Orders",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Weight",
                table: "OrderLineItems",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FromEmail",
                table: "EmailTemplates",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FromName",
                table: "EmailTemplates",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActorName",
                table: "CustomerBlacklistEvents",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IpAddress",
                table: "CustomerBlacklistEvents",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "CustomerBlacklistEvents",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "CustomerBlacklist",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IpAddress",
                table: "ContactUsEnquiries",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceUrl",
                table: "ContactUsEnquiries",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FollowUpRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SendAfterDays = table.Column<int>(type: "int", nullable: false),
                    SendAfterMinutes = table.Column<int>(type: "int", nullable: false),
                    TemplateKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SenderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SenderEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CancelOnOrder = table.Column<bool>(type: "bit", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FollowUpRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SignedUpOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockNotifications_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StockNotifications_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UrlRedirects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourcePath = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TargetUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false, defaultValue: 301),
                    IsAutoGenerated = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UrlRedirects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FollowUpLog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SentOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CartReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FollowUpLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FollowUpLog_FollowUpRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "FollowUpRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRecords_CartReference",
                table: "PaymentRecords",
                column: "CartReference");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_FollowUpRuleId",
                table: "Orders",
                column: "FollowUpRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_Email",
                table: "FollowUpLog",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_FollowUpLog_RuleId",
                table: "FollowUpLog",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_StockNotifications_CustomerId",
                table: "StockNotifications",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_StockNotifications_ProductId_SentOnUtc",
                table: "StockNotifications",
                columns: new[] { "ProductId", "SentOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UrlRedirects_SourcePath",
                table: "UrlRedirects",
                column: "SourcePath",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_FollowUpRules_FollowUpRuleId",
                table: "Orders",
                column: "FollowUpRuleId",
                principalTable: "FollowUpRules",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_FollowUpRules_FollowUpRuleId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "FollowUpLog");

            migrationBuilder.DropTable(
                name: "StockNotifications");

            migrationBuilder.DropTable(
                name: "UrlRedirects");

            migrationBuilder.DropTable(
                name: "FollowUpRules");

            migrationBuilder.DropIndex(
                name: "IX_PaymentRecords_CartReference",
                table: "PaymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_Orders_FollowUpRuleId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AllowPromotion",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Reply",
                table: "ProductReviews");

            migrationBuilder.DropColumn(
                name: "CartReference",
                table: "PaymentRecords");

            migrationBuilder.DropColumn(
                name: "CustomerIp",
                table: "PaymentRecords");

            migrationBuilder.DropColumn(
                name: "EmailzGroupId",
                table: "Overlays");

            migrationBuilder.DropColumn(
                name: "EmailzListId",
                table: "Overlays");

            migrationBuilder.DropColumn(
                name: "EmailzSaveTo",
                table: "Overlays");

            migrationBuilder.DropColumn(
                name: "CustomerNotified",
                table: "OrderStatusHistory");

            migrationBuilder.DropColumn(
                name: "CheckoutMethod",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CreditTotal",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CustomerIp",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FollowUpRuleId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Referer",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SiteDomain",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Weight",
                table: "OrderLineItems");

            migrationBuilder.DropColumn(
                name: "FromEmail",
                table: "EmailTemplates");

            migrationBuilder.DropColumn(
                name: "FromName",
                table: "EmailTemplates");

            migrationBuilder.DropColumn(
                name: "ActorName",
                table: "CustomerBlacklistEvents");

            migrationBuilder.DropColumn(
                name: "IpAddress",
                table: "CustomerBlacklistEvents");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "CustomerBlacklistEvents");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "CustomerBlacklist");

            migrationBuilder.DropColumn(
                name: "IpAddress",
                table: "ContactUsEnquiries");

            migrationBuilder.DropColumn(
                name: "SourceUrl",
                table: "ContactUsEnquiries");

            migrationBuilder.AlterColumn<Guid>(
                name: "OrderId",
                table: "PaymentRecords",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
