using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerce.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261226114626_AddOrderRefund : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RefundId",
            table: "Orders",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_RefundId",
            table: "Orders",
            column: "RefundId",
            unique: true,
            filter: "[RefundId] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_RefundId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "RefundId",
            table: "Orders");
    }
}
