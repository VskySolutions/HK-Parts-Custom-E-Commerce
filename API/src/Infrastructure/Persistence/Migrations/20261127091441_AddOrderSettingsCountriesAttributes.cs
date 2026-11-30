using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderSettingsCountriesAttributes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "OrderNumberSequence",
                startValue: 1001L);

            migrationBuilder.CreateTable(
                name: "OrderAttributes",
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
                    table.PrimaryKey("PK_OrderAttributes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrderAttributeChoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderAttributeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderAttributeChoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderAttributeChoices_OrderAttributes_OrderAttributeId",
                        column: x => x.OrderAttributeId,
                        principalTable: "OrderAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderAttributeValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderAttributeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderAttributeValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderAttributeValues_OrderAttributes_OrderAttributeId",
                        column: x => x.OrderAttributeId,
                        principalTable: "OrderAttributes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OrderAttributeValues_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderAttributeChoices_OrderAttributeId_SortOrder",
                table: "OrderAttributeChoices",
                columns: new[] { "OrderAttributeId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderAttributes_Code",
                table: "OrderAttributes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderAttributeValues_OrderAttributeId",
                table: "OrderAttributeValues",
                column: "OrderAttributeId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderAttributeValues_OrderId_OrderAttributeId",
                table: "OrderAttributeValues",
                columns: new[] { "OrderId", "OrderAttributeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderAttributeChoices");

            migrationBuilder.DropTable(
                name: "OrderAttributeValues");

            migrationBuilder.DropTable(
                name: "OrderAttributes");

            migrationBuilder.DropSequence(
                name: "OrderNumberSequence");
        }
    }
}
