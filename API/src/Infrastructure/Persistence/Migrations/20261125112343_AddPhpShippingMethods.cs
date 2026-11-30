using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPhpShippingMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TableRateBy",
                table: "ShippingMethods",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FreeShipping",
                table: "CouponCodes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // The four PHP methods always exist there with an on/off switch: add the missing ones, switched off.
            // Pickup is on, because collect-in-store already works (the store and platform switches still apply).
            migrationBuilder.Sql(@"
EXEC(N'
INSERT INTO [ShippingMethods] ([Id], [Name], [MethodType], [TableRateBy], [FlatRatePerItem], [InternationalViaUsps], [IsEnabled], [DisplayOrder], [Deleted], [CreatedOnUtc], [UpdatedOnUtc])
SELECT NEWID(), v.[Name], v.[MethodType], v.[TableRateBy], 0, 0, v.[IsEnabled], v.[DisplayOrder], 0, SYSUTCDATETIME(), SYSUTCDATETIME()
FROM (VALUES
    (N''Free Shipping'', 3, NULL, 0, 1),
    (N''Flat Rate'', 0, NULL, 0, 2),
    (N''Table Rate'', 5, N''Weight'', 0, 3),
    (N''In Store Pickup'', 6, NULL, 1, 6)) AS v([Name], [MethodType], [TableRateBy], [IsEnabled], [DisplayOrder])
WHERE NOT EXISTS (SELECT 1 FROM [ShippingMethods] m WHERE m.[MethodType] = v.[MethodType] AND m.[Deleted] = 0);
');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TableRateBy",
                table: "ShippingMethods");

            migrationBuilder.DropColumn(
                name: "FreeShipping",
                table: "CouponCodes");
        }
    }
}
