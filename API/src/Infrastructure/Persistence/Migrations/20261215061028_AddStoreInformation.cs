using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreInformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "Stores",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hours",
                table: "Stores",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // Store Information: the shared email footer gains the customer-service line (phone, hours, support
            // email). Only templates that still have the seeded footer are touched; already-updated ones are skipped.
            migrationBuilder.Sql(
                "UPDATE [EmailTemplates] SET [HtmlBody] = REPLACE([HtmlBody], N'{{footerAddress}}</p>', N'{{footerAddress}}</p>{{storeContactBlock}}') " +
                "WHERE [HtmlBody] LIKE N'%{{footerAddress}}</p>%' AND [HtmlBody] NOT LIKE N'%{{storeContactBlock}}%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [EmailTemplates] SET [HtmlBody] = REPLACE([HtmlBody], N'{{storeContactBlock}}', N'') " +
                "WHERE [HtmlBody] LIKE N'%{{storeContactBlock}}%';");

            migrationBuilder.DropColumn(
                name: "DisplayName",
                table: "Stores");

            migrationBuilder.DropColumn(
                name: "Hours",
                table: "Stores");
        }
    }
}
