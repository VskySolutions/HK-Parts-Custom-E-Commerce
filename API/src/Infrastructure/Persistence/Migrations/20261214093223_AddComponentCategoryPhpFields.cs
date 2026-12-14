using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComponentCategoryPhpFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ProtectComment",
                table: "RecaptchaConfigs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Body",
                table: "CMSComponentCategories",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CssClass",
                table: "CMSComponentCategories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image2Alt",
                table: "CMSComponentCategories",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Image2MediaId",
                table: "CMSComponentCategories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageAlt",
                table: "CMSComponentCategories",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageMediaId",
                table: "CMSComponentCategories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentCategories_Image2MediaId",
                table: "CMSComponentCategories",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentCategories_ImageMediaId",
                table: "CMSComponentCategories",
                column: "ImageMediaId");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSComponentCategories_Media_Image2MediaId",
                table: "CMSComponentCategories",
                column: "Image2MediaId",
                principalTable: "Media",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSComponentCategories_Media_ImageMediaId",
                table: "CMSComponentCategories",
                column: "ImageMediaId",
                principalTable: "Media",
                principalColumn: "Id");

            // Media articles take visitor comments, as on the live PHP site (components.has_comments = 1):
            // switch the "comments" field on for the Media component where it is still off.
            migrationBuilder.Sql(@"
UPDATE c SET FieldsJson = JSON_MODIFY(c.FieldsJson, '$[' + j.[key] + '].enabled', CAST(1 AS bit))
FROM CMSComponents c
CROSS APPLY OPENJSON(c.FieldsJson) j
WHERE c.Alias = N'media' AND ISJSON(c.FieldsJson) = 1
  AND JSON_VALUE(j.value, '$.key') = N'comments'
  AND ISNULL(JSON_VALUE(j.value, '$.enabled'), N'false') <> N'true';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CMSComponentCategories_Media_Image2MediaId",
                table: "CMSComponentCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSComponentCategories_Media_ImageMediaId",
                table: "CMSComponentCategories");

            migrationBuilder.DropIndex(
                name: "IX_CMSComponentCategories_Image2MediaId",
                table: "CMSComponentCategories");

            migrationBuilder.DropIndex(
                name: "IX_CMSComponentCategories_ImageMediaId",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "ProtectComment",
                table: "RecaptchaConfigs");

            migrationBuilder.DropColumn(
                name: "Body",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "CssClass",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "Image2Alt",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "Image2MediaId",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "ImageAlt",
                table: "CMSComponentCategories");

            migrationBuilder.DropColumn(
                name: "ImageMediaId",
                table: "CMSComponentCategories");
        }
    }
}
