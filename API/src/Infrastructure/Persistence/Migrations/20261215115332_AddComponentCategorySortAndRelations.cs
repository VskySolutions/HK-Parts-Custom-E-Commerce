using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComponentCategorySortAndRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortInCategory",
                table: "CMSComponentEntryComponentCategories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortInEntry",
                table: "CMSComponentEntryComponentCategories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CMSComponentCategoryRelations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentCategoryRelations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentCategoryRelations_CMSComponentCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CMSComponentCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentCategoryRelations_CategoryId_Kind_TargetId",
                table: "CMSComponentCategoryRelations",
                columns: new[] { "CategoryId", "Kind", "TargetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentCategoryRelations_Kind_TargetId",
                table: "CMSComponentCategoryRelations",
                columns: new[] { "Kind", "TargetId" });

            // Start both orders from what the lists show today: entries in a category by their list order,
            // an entry's categories (components set to "Sort categories by entry" only) main category first, then category order.
            // EXEC: in the idempotent script this batch is compiled before the new columns exist.
            migrationBuilder.Sql(@"EXEC(N'
WITH x AS (
    SELECT l.Id, ROW_NUMBER() OVER (PARTITION BY l.CategoryId ORDER BY e.DisplayOrder, e.Name) - 1 AS rn
    FROM [CMSComponentEntryComponentCategories] l JOIN [CMSComponentEntries] e ON e.Id = l.EntryId
)
UPDATE l SET SortInCategory = x.rn FROM [CMSComponentEntryComponentCategories] l JOIN x ON x.Id = l.Id;

WITH y AS (
    SELECT l.Id, ROW_NUMBER() OVER (PARTITION BY l.EntryId
        ORDER BY CASE WHEN e.CategoryId = l.CategoryId THEN 0 ELSE 1 END, c.DisplayOrder, c.Name) - 1 AS rn
    FROM [CMSComponentEntryComponentCategories] l
    JOIN [CMSComponentEntries] e ON e.Id = l.EntryId
    JOIN [CMSComponentCategories] c ON c.Id = l.CategoryId
    JOIN [CMSComponents] m ON m.Id = e.ComponentId
    WHERE m.SortByCategory = 2
)
UPDATE l SET SortInEntry = y.rn FROM [CMSComponentEntryComponentCategories] l JOIN y ON y.Id = l.Id;')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CMSComponentCategoryRelations");

            migrationBuilder.DropColumn(
                name: "SortInCategory",
                table: "CMSComponentEntryComponentCategories");

            migrationBuilder.DropColumn(
                name: "SortInEntry",
                table: "CMSComponentEntryComponentCategories");
        }
    }
}
