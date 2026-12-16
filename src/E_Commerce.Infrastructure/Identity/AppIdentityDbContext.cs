using E_Commerce.Domain.Identity;
using E_Commerce.Infrastructure.Identity.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>
/// The database context for users and roles. It is a second context on purpose: the catalog
/// (<c>StoreDbContext</c>) and the accounts have different reasons to change, are migrated
/// separately, and the accounts can later move to another database without touching the catalog.
/// </summary>
public sealed class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    /// <summary>
    /// All identity tables go in this schema, so they never mix with the catalog tables in <c>dbo</c>.
    /// </summary>
    public const string Schema = "identity";

    public DbSet<UserAddress> UserAddresses => Set<UserAddress>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema(Schema);

        builder.ApplyConfigurationsFromAssembly(typeof(AppIdentityDbContext).Assembly,
            type => type.Namespace == typeof(AppUserConfiguration).Namespace);
    }
}
