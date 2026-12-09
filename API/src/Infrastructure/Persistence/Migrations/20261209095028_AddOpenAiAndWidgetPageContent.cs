using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOpenAiAndWidgetPageContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Body",
                table: "CMSWidgetPages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "CMSWidgetPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image2Alt",
                table: "CMSWidgetPages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Image2MediaId",
                table: "CMSWidgetPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageAlt",
                table: "CMSWidgetPages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageMediaId",
                table: "CMSWidgetPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Credentials_OpenAi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApiKey = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsProduction = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TransactionFeePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Credentials_OpenAi", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgetPages_CategoryId",
                table: "CMSWidgetPages",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgetPages_Image2MediaId",
                table: "CMSWidgetPages",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgetPages_ImageMediaId",
                table: "CMSWidgetPages",
                column: "ImageMediaId");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSWidgetPages_CMSComponentCategories_CategoryId",
                table: "CMSWidgetPages",
                column: "CategoryId",
                principalTable: "CMSComponentCategories",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSWidgetPages_Media_Image2MediaId",
                table: "CMSWidgetPages",
                column: "Image2MediaId",
                principalTable: "Media",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CMSWidgetPages_Media_ImageMediaId",
                table: "CMSWidgetPages",
                column: "ImageMediaId",
                principalTable: "Media",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CMSWidgetPages_CMSComponentCategories_CategoryId",
                table: "CMSWidgetPages");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSWidgetPages_Media_Image2MediaId",
                table: "CMSWidgetPages");

            migrationBuilder.DropForeignKey(
                name: "FK_CMSWidgetPages_Media_ImageMediaId",
                table: "CMSWidgetPages");

            migrationBuilder.DropTable(
                name: "Credentials_OpenAi");

            migrationBuilder.DropIndex(
                name: "IX_CMSWidgetPages_CategoryId",
                table: "CMSWidgetPages");

            migrationBuilder.DropIndex(
                name: "IX_CMSWidgetPages_Image2MediaId",
                table: "CMSWidgetPages");

            migrationBuilder.DropIndex(
                name: "IX_CMSWidgetPages_ImageMediaId",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "Body",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "Image2Alt",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "Image2MediaId",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "ImageAlt",
                table: "CMSWidgetPages");

            migrationBuilder.DropColumn(
                name: "ImageMediaId",
                table: "CMSWidgetPages");
        }
    }
}
