using HKPartsEcommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Data only (no model change, so no Designer/snapshot edit). PHP Media has Catalog Assn. → Categories + Products.
    /// AddComponentEntryPhpParity meant to switch Media's "productCategories" on, but skipped components whose
    /// FieldsJson already had a summaryHeading key — so on existing DBs Media kept it off and the Categories sub-tab
    /// never showed. Turns it on (or appends it when missing). Same SQL as db-script 61. Safe to run twice.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261204090000_EnableMediaProductCategories")]
    public partial class EnableMediaProductCategories : Migration
    {
        internal const string Sql = """
UPDATE [CMSComponents]
SET [FieldsJson] = REPLACE([FieldsJson], N'{"key":"productCategories","enabled":false', N'{"key":"productCategories","enabled":true'),
    [UpdatedOnUtc] = SYSUTCDATETIME()
WHERE [Alias] = N'media' AND [Deleted] = 0
  AND [FieldsJson] LIKE N'%{"key":"productCategories","enabled":false%';

UPDATE [CMSComponents]
SET [FieldsJson] = LEFT([FieldsJson], LEN([FieldsJson]) - 1)
        + CASE WHEN LEN([FieldsJson]) > 2 THEN N',' ELSE N'' END
        + N'{"key":"productCategories","enabled":true,"label":"Product Categories"}]',
    [UpdatedOnUtc] = SYSUTCDATETIME()
WHERE [Alias] = N'media' AND [Deleted] = 0
  AND RIGHT(RTRIM([FieldsJson]), 1) = N']'
  AND [FieldsJson] NOT LIKE N'%"productCategories"%';
""";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(Sql);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data switch only; leave the component's field settings as they are.
        }
    }
}
