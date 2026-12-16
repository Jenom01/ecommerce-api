using E_Commerce.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Identity.Configurations;

/// <summary>
/// Creates the three roles in the database through the migration, so they exist in every environment,
/// not only where the Development seeder runs. The ids and stamps are fixed values: random ones
/// would produce a different migration every time the model is built.
/// </summary>
internal sealed class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        builder.HasData(
            new IdentityRole<Guid>
            {
                Id = new Guid("fad34b57-f237-48f0-81ef-c6afb6f96cb8"),
                Name = Roles.SuperAdmin,
                NormalizedName = Roles.SuperAdmin.ToUpperInvariant(),
                ConcurrencyStamp = "fad34b57-f237-48f0-81ef-c6afb6f96cb8"
            },
            new IdentityRole<Guid>
            {
                Id = new Guid("6f1c3a52-8d44-4b6e-9a57-2c1d0e7b9a10"),
                Name = Roles.Admin,
                NormalizedName = Roles.Admin.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c3a52-8d44-4b6e-9a57-2c1d0e7b9a10"
            },
            new IdentityRole<Guid>
            {
                Id = new Guid("b3d7e8a4-5c21-4f90-8e36-71a9c4d2f0b5"),
                Name = Roles.Customer,
                NormalizedName = Roles.Customer.ToUpperInvariant(),
                ConcurrencyStamp = "b3d7e8a4-5c21-4f90-8e36-71a9c4d2f0b5"
            });
    }
}
