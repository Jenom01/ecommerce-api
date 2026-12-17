using E_Commerce.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Identity.Configurations;

internal sealed class UserAddressConfiguration : IEntityTypeConfiguration<UserAddress>
{
    public void Configure(EntityTypeBuilder<UserAddress> builder)
    {
        builder.ToTable("UserAddresses");

        builder.Property(a => a.FirstName)
            .HasMaxLength(UserAddress.MaxFieldLength);

        builder.Property(a => a.LastName)
            .HasMaxLength(UserAddress.MaxFieldLength);

        builder.Property(a => a.Street)
            .HasMaxLength(UserAddress.MaxFieldLength);

        builder.Property(a => a.City)
            .HasMaxLength(UserAddress.MaxFieldLength);

        builder.Property(a => a.Country)
            .HasMaxLength(UserAddress.MaxFieldLength);

        builder.Property(a => a.NormalizedKey)
            .HasMaxLength(UserAddress.MaxKeyLength);

        // Many addresses per user. There is no collection on AppUser: addresses are always
        // loaded through IIdentityService, so a navigation property would only invite lazy mistakes.
        // Cascade: deleting the account deletes its addresses.
        builder.HasOne<AppUser>()
               .WithMany()
               .HasForeignKey(a => a.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // The database guarantees at most one default per user: a unique index over UserId that
        // only includes the rows where IsDefault is true. Users with ten non-default rows are fine.
        // [IsDefault] = 1 is SQL Server syntax, which is what this solution uses.
        builder.HasIndex(a => a.UserId, "IX_UserAddresses_UserId_Default")
               .IsUnique()
               .HasFilter("[IsDefault] = 1");

        // One user cannot hold the same normalized address twice. The service checks first and returns a
        // friendly 409; this index is the guarantee when two requests arrive at the same moment.
        builder.HasIndex(a => new { a.UserId, a.NormalizedKey }, "IX_UserAddresses_UserId_NormalizedKey")
               .IsUnique();
    }
}
