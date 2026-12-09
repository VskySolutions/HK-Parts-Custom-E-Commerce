using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCmsPagePhpSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ActiveAtUtc",
                table: "CMSPages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanDelete",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanEdit",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanEditUrl",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanHaveSubpages",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanScript",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "CanStyle",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CssClass",
                table: "CMSPages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DisplayInSitemap",
                table: "CMSPages",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Embed",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpireAtUtc",
                table: "CMSPages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtraJson",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image2Alt",
                table: "CMSPages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Image2MediaId",
                table: "CMSPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageAlt",
                table: "CMSPages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageMediaId",
                table: "CMSPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MenuText",
                table: "CMSPages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                table: "CMSPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scripts",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShortDescription",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Styles",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TabsJson",
                table: "CMSPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Template",
                table: "CMSPages",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "1column");

            migrationBuilder.CreateTable(
                name: "CMSPageDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DraftType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSPageDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSPageDrafts_CMSPages_PageId",
                        column: x => x.PageId,
                        principalTable: "CMSPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSPages_Image2MediaId",
                table: "CMSPages",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSPages_ImageMediaId",
                table: "CMSPages",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSPages_ParentId_DisplayOrder",
                table: "CMSPages",
                columns: new[] { "ParentId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSPageDrafts_PageId_CreatedOnUtc",
                table: "CMSPageDrafts",
                columns: new[] { "PageId", "CreatedOnUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_CMSPages_CMSPages_ParentId",
                table: "CMSPages",
                column: "ParentId",
                principalTable: "CMSPages",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSPages_Media_Image2MediaId",
                table: "CMSPages",
                column: "Image2MediaId",
                principalTable: "Media",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSPages_Media_ImageMediaId",
                table: "CMSPages",
                column: "ImageMediaId",
                principalTable: "Media",
                principalColumn: "Id");

            // PHP content_pages carry-over: view templates of the pages that exist here, and the PHP Sitemap page.
            migrationBuilder.Sql(@"
UPDATE [CMSPages] SET [Template] = N'content' WHERE [Slug] = N'contact-us' AND [Template] = N'1column';
UPDATE [CMSPages] SET [Template] = N'home' WHERE [Slug] = N'home-page' AND [Template] = N'1column';
IF NOT EXISTS (SELECT 1 FROM [CMSPages] WHERE [Slug] = N'sitemap' AND [Deleted] = 0)
INSERT INTO [CMSPages] ([Id],[Title],[Slug],[Body],[Status],[PageGroupId],[DisplayOrder],[ShowInTopBar],[ShowInFooter],[IsSystemPage],[Deleted],[CreatedOnUtc],[UpdatedOnUtc],[Template],[DisplayInSitemap])
VALUES ('5b1e1a3c-6d43-4f0e-9c1d-29a1c0de0029', N'Sitemap', N'sitemap', NULL, 1, NULL, 8, 0, 0, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME(), N'sitemap', 0);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CMSPages_CMSPages_ParentId",
                table: "CMSPages");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSPages_Media_Image2MediaId",
                table: "CMSPages");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSPages_Media_ImageMediaId",
                table: "CMSPages");

            migrationBuilder.DropTable(
                name: "CMSPageDrafts");

            migrationBuilder.DropIndex(
                name: "IX_CMSPages_Image2MediaId",
                table: "CMSPages");

            migrationBuilder.DropIndex(
                name: "IX_CMSPages_ImageMediaId",
                table: "CMSPages");

            migrationBuilder.DropIndex(
                name: "IX_CMSPages_ParentId_DisplayOrder",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ActiveAtUtc",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanDelete",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanEdit",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanEditUrl",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanHaveSubpages",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanScript",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CanStyle",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "CssClass",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "DisplayInSitemap",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Embed",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ExpireAtUtc",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ExtraJson",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Image2Alt",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Image2MediaId",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ImageAlt",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ImageMediaId",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "MenuText",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Scripts",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "ShortDescription",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Styles",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "TabsJson",
                table: "CMSPages");

            migrationBuilder.DropColumn(
                name: "Template",
                table: "CMSPages");
        }
    }
}
