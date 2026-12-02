using HKPartsEcommerce.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Data-only: imports the PHP site's Layout content (blocks, marketing panels, CTAs, component
    /// categories/entries, widgets + page placements, overlay campaigns) and a "home-page" system CMS page
    /// that hosts the home widgets. Every statement is idempotent; nothing existing is overwritten except
    /// the five seeded components' field definitions, which are corrected to the PHP field sets.
    /// </summary>
    public partial class ImportPhpLayoutContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(PhpLayoutContent.Sql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Imported content is left in place: by now it may have been edited in the admin.
        }
    }
}
