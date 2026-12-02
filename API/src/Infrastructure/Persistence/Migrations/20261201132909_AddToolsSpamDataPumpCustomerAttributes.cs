using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddToolsSpamDataPumpCustomerAttributes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerAttributes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAttributes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DataBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Processed = table.Column<int>(type: "int", nullable: false),
                    Updated = table.Column<int>(type: "int", nullable: false),
                    Skipped = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StartedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    StartedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SpamLogEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FormType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpamLogEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAttributeChoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerAttributeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAttributeChoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerAttributeChoices_CustomerAttributes_CustomerAttributeId",
                        column: x => x.CustomerAttributeId,
                        principalTable: "CustomerAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAttributeValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerAttributeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAttributeValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerAttributeValues_CustomerAttributes_CustomerAttributeId",
                        column: x => x.CustomerAttributeId,
                        principalTable: "CustomerAttributes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CustomerAttributeValues_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DataBatchErrors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DataBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Row = table.Column<int>(type: "int", nullable: false),
                    Sku = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataBatchErrors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DataBatchErrors_DataBatches_DataBatchId",
                        column: x => x.DataBatchId,
                        principalTable: "DataBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAttributeChoices_CustomerAttributeId_SortOrder",
                table: "CustomerAttributeChoices",
                columns: new[] { "CustomerAttributeId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAttributes_Code",
                table: "CustomerAttributes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAttributeValues_CustomerAttributeId",
                table: "CustomerAttributeValues",
                column: "CustomerAttributeId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAttributeValues_CustomerId_CustomerAttributeId",
                table: "CustomerAttributeValues",
                columns: new[] { "CustomerId", "CustomerAttributeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DataBatchErrors_DataBatchId_Row",
                table: "DataBatchErrors",
                columns: new[] { "DataBatchId", "Row" });

            migrationBuilder.CreateIndex(
                name: "IX_DataBatches_StartedOnUtc",
                table: "DataBatches",
                column: "StartedOnUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SpamLogEntries_CreatedOnUtc",
                table: "SpamLogEntries",
                column: "CreatedOnUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SpamLogEntries_Email_IpAddress_CreatedOnUtc",
                table: "SpamLogEntries",
                columns: new[] { "Email", "IpAddress", "CreatedOnUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerAttributeChoices");

            migrationBuilder.DropTable(
                name: "CustomerAttributeValues");

            migrationBuilder.DropTable(
                name: "DataBatchErrors");

            migrationBuilder.DropTable(
                name: "SpamLogEntries");

            migrationBuilder.DropTable(
                name: "CustomerAttributes");

            migrationBuilder.DropTable(
                name: "DataBatches");
        }
    }
}
