using E_Commerce.Infrastructure.Data;
using E_Commerce.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.API.Extensions
{
    internal static class DatabaseExtensions
    {
        /// <summary>Applies migrations and seeds data. We call it in development only.</summary>
        public static async Task InitializeDatabaseAsync(this WebApplication app)
        {
            await using var scope = app.Services.CreateAsyncScope();

            await scope.ServiceProvider.GetRequiredService<StoreDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync();
        }
    }
}
