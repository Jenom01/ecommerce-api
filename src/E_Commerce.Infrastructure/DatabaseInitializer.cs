using E_Commerce.Infrastructure.Data;
using E_Commerce.Infrastructure.Data.Seed;
using E_Commerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Infrastructure;

public static class DatabaseInitializer
{
    /// <summary>Applies migrations and seeds data. We call it in development only.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<StoreDbContext>().Database.MigrateAsync(ct);
        await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Database.MigrateAsync(ct);
        await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(ct);
        await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync(ct);
    }
}
