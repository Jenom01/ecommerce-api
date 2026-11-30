using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerce.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261130181605_UpdateProductModel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_ProductTypes_Name",
            table: "ProductTypes",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_ProductBrands_Name",
            table: "ProductBrands",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ProductTypes_Name",
            table: "ProductTypes");

        migrationBuilder.DropIndex(
            name: "IX_ProductBrands_Name",
            table: "ProductBrands");
    }
}
