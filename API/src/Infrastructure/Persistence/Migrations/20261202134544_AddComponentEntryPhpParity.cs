using System;
using HKPartsEcommerce.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComponentEntryPhpParity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Alias",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BodyHeading",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "H1Tag",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SummaryHeading",
                table: "CMSComponentEntries",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CMSComponentComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Author = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    ReplyToId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsAdminReply = table.Column<bool>(type: "bit", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentComments_CMSComponentComments_ReplyToId",
                        column: x => x.ReplyToId,
                        principalTable: "CMSComponentComments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSComponentComments_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentEntryComponentCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntryComponentCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryComponentCategories_CMSComponentCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CMSComponentCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryComponentCategories_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentComments_ComponentId_IsApproved",
                table: "CMSComponentComments",
                columns: new[] { "ComponentId", "IsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentComments_EntryId_IsApproved",
                table: "CMSComponentComments",
                columns: new[] { "EntryId", "IsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentComments_ReplyToId",
                table: "CMSComponentComments",
                column: "ReplyToId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryComponentCategories_CategoryId",
                table: "CMSComponentEntryComponentCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryComponentCategories_EntryId_CategoryId",
                table: "CMSComponentEntryComponentCategories",
                columns: new[] { "EntryId", "CategoryId" },
                unique: true);
            migrationBuilder.Sql(HKPartsEcommerce.Infrastructure.Persistence.Seed.ComponentEntryPhpParity.Sql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CMSComponentComments");

            migrationBuilder.DropTable(
                name: "CMSComponentEntryComponentCategories");

            migrationBuilder.DropColumn(
                name: "Alias",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "BodyHeading",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "H1Tag",
                table: "CMSComponentEntries");

            migrationBuilder.DropColumn(
                name: "SummaryHeading",
                table: "CMSComponentEntries");

            // PHP data: category links, aliases, component switches (see Seed/ComponentEntryPhpParity).
            migrationBuilder.Sql(ComponentEntryPhpParity.Sql);
        }
    }
}
