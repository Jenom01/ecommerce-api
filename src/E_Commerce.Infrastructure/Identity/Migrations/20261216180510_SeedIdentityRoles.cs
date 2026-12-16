using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace E_Commerce.Infrastructure.Identity.Migrations;

/// <inheritdoc />
public partial class _20261216180510_SeedIdentityRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "identity",
            table: "AspNetRoles",
            columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
            values: new object[,]
            {
                { new Guid("6f1c3a52-8d44-4b6e-9a57-2c1d0e7b9a10"), "6f1c3a52-8d44-4b6e-9a57-2c1d0e7b9a10", "Admin", "ADMIN" },
                { new Guid("b3d7e8a4-5c21-4f90-8e36-71a9c4d2f0b5"), "b3d7e8a4-5c21-4f90-8e36-71a9c4d2f0b5", "Customer", "CUSTOMER" },
                { new Guid("fad34b57-f237-48f0-81ef-c6afb6f96cb8"), "fad34b57-f237-48f0-81ef-c6afb6f96cb8", "SuperAdmin", "SUPERADMIN" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "identity",
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: new Guid("6f1c3a52-8d44-4b6e-9a57-2c1d0e7b9a10"));

        migrationBuilder.DeleteData(
            schema: "identity",
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: new Guid("b3d7e8a4-5c21-4f90-8e36-71a9c4d2f0b5"));

        migrationBuilder.DeleteData(
            schema: "identity",
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: new Guid("fad34b57-f237-48f0-81ef-c6afb6f96cb8"));
    }
}
