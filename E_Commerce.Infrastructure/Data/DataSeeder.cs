using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace E_Commerce.Infrastructure.Data
{
    internal class DataSeeder(StoreDbContext dbContext) : IDataSeeder
    {
        private static readonly JsonSerializerOptions JsonOptions
            = new() { PropertyNameCaseInsensitive = true };

        public async Task SeedAsync(CancellationToken ct = default)
        {
            await dbContext.Database.MigrateAsync(ct);

            await SeedFileAsync<ProductBrand>("brands.json", ct);
            await SeedFileAsync<ProductType>("types.json", ct);
            await SeedFileAsync<Product>("products.json", ct);
        }

        private async Task SeedFileAsync<TEntity>(string fileName, CancellationToken ct)
            where TEntity : class
        {
            if (await dbContext.Set<TEntity>().AnyAsync(ct)) return;

            var path = Path.Combine(AppContext.BaseDirectory, "Data", "DataSeed", fileName);
            await using var stream = File.OpenRead(path);
            var items = await JsonSerializer.DeserializeAsync<List<TEntity>>(stream, JsonOptions, ct);
            if (items is not { Count: > 0 }) return;

            foreach (var item in items)
            {
                dbContext.Set<TEntity>().Add(item);
                await dbContext.SaveChangesAsync(ct);
            }
        }
    }
}
