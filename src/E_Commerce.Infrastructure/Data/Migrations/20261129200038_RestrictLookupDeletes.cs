using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerce.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129200038_RestrictLookupDeletes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Products_ProductBrands_BrandId",
            table: "Products");

        migrationBuilder.DropForeignKey(
            name: "FK_Products_ProductTypes_TypeId",
            table: "Products");

        migrationBuilder.AddForeignKey(
            name: "FK_Products_ProductBrands_BrandId",
            table: "Products",
            column: "BrandId",
            principalTable: "ProductBrands",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Products_ProductTypes_TypeId",
            table: "Products",
            column: "TypeId",
            principalTable: "ProductTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Products_ProductBrands_BrandId",
            table: "Products");

        migrationBuilder.DropForeignKey(
            name: "FK_Products_ProductTypes_TypeId",
            table: "Products");

        migrationBuilder.AddForeignKey(
            name: "FK_Products_ProductBrands_BrandId",
            table: "Products",
            column: "BrandId",
            principalTable: "ProductBrands",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Products_ProductTypes_TypeId",
            table: "Products",
            column: "TypeId",
            principalTable: "ProductTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
