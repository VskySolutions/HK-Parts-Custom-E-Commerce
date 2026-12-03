using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComponentPhpSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoryFieldsJson",
                table: "CMSComponents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "CategoryRelatedComponentsJson",
                table: "CMSComponents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "ExtraFieldsJson",
                table: "CMSComponents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "HoursTimezone",
                table: "CMSComponents",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                table: "CMSComponents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatedComponentsJson",
                table: "CMSComponents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "SecurityCheckName",
                table: "CMSComponents",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecurityCheckValue",
                table: "CMSComponents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecurityDeniedMessage",
                table: "CMSComponents",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SecurityLevel",
                table: "CMSComponents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SecurityType",
                table: "CMSComponents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SortByCategory",
                table: "CMSComponents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Address1",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Address2",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "CMSComponentEntries",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtraJson",
                table: "CMSComponentEntries",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HoursJson",
                table: "CMSComponentEntries",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "CMSComponentEntries",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "CMSComponentEntries",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentEntryId",
                table: "CMSComponentEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "CMSComponentEntries",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Zip",
                table: "CMSComponentEntries",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtraJson",
                table: "CMSComponentCategories",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CMSComponentEntryRelations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelatedEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntryRelations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryRelations_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryRelations_CMSComponentEntries_RelatedEntryId",
                        column: x => x.RelatedEntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponents_ParentId",
                table: "CMSComponents",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_ComponentId_ParentEntryId",
                table: "CMSComponentEntries",
                columns: new[] { "ComponentId", "ParentEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_ParentEntryId",
                table: "CMSComponentEntries",
                column: "ParentEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryRelations_EntryId_RelatedEntryId",
                table: "CMSComponentEntryRelations",
                columns: new[] { "EntryId", "RelatedEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryRelations_RelatedEntryId",
                table: "CMSComponentEntryRelations",
                column: "RelatedEntryId");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSComponentEntries_CMSComponentEntries_ParentEntryId",
                table: "CMSComponentEntries",
                column: "ParentEntryId",
                principalTable: "CMSComponentEntries",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSComponents_CMSComponents_ParentId",
                table: "CMSComponents",
                column: "ParentId",
                principalTable: "CMSComponents",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CMSComponentEntries_CMSComponentEntries_ParentEntryId",
                table: "CMSComponentEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSComponents_CMSComponents_ParentId",
                table: "CMSComponents");

            migrationBuilder.DropTable(
                name: "CMSComponentEntryRelations");

            migrationBuilder.DropIndex(
                name: "IX_CMSComponents_ParentId",
                table: "CMSComponents");

            migrationBuilder.DropIndex(
                name: "IX_CMSComponentEntries_ComponentId_ParentEntryId",
                table: "CMSComponentEntries");

            migrationBuilder.DropIndex(
                name: "IX_CMSComponentEntries_ParentEntryId",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "CategoryFieldsJson",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "CategoryRelatedComponentsJson",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "ExtraFieldsJson",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "HoursTimezone",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "RelatedComponentsJson",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SecurityCheckName",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SecurityCheckValue",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SecurityDeniedMessage",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SecurityLevel",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SecurityType",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "SortByCategory",
                table: "CMSComponents");

            migrationBuilder.DropColumn(
                name: "Address1",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "Address2",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "City",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "ExtraJson",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "HoursJson",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "ParentEntryId",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "State",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "Zip",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "ExtraJson",
                table: "CMSComponentCategories");
        }
    }
}
