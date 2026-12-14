using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockSystem.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CaseInsensitiveUniqueNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL compares text case-sensitively, so the plain unique indexes would allow both
            // "HT-001" and "ht-001". These keep the uniqueness case-insensitive, enforced by the database.
            migrationBuilder.Sql("""CREATE UNIQUE INDEX "IX_Products_SKU_Lower" ON "Products" (lower("SKU"));""");
            migrationBuilder.Sql("""CREATE UNIQUE INDEX "IX_Categories_Name_Lower" ON "Categories" (lower("Name"));""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX "IX_Products_SKU_Lower";""");
            migrationBuilder.Sql("""DROP INDEX "IX_Categories_Name_Lower";""");
        }
    }
}
