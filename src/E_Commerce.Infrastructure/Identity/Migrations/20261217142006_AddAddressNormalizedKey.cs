using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerce.Infrastructure.Identity.Migrations;

/// <inheritdoc />
public partial class _20261217142006_AddAddressNormalizedKey : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "NormalizedKey",
            schema: "identity",
            table: "UserAddresses",
            type: "nvarchar(254)",
            maxLength: 254,
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql(
            "UPDATE [identity].[UserAddresses] SET [NormalizedKey] = CONVERT(nvarchar(36), [Id]);");

        migrationBuilder.CreateIndex(
            name: "IX_UserAddresses_UserId_NormalizedKey",
            schema: "identity",
            table: "UserAddresses",
            columns: new[] { "UserId", "NormalizedKey" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_UserAddresses_UserId_NormalizedKey",
            schema: "identity",
            table: "UserAddresses");

        migrationBuilder.DropColumn(
            name: "NormalizedKey",
            schema: "identity",
            table: "UserAddresses");
    }
}
