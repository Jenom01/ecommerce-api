using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace E_Commerce.Infrastructure.Data.Seed
{
    internal class DataSeeder(StoreDbContext dbContext) : IDataSeeder
    {
        private static readonly JsonSerializerOptions JsonOptions
            = new() { PropertyNameCaseInsensitive = true };

        private sealed record LookupSeed(string Name);
        private sealed record ProductSeed(string Name, string Description, string PictureUrl,
            decimal Price, int BrandId, int TypeId);

        public async Task SeedAsync(CancellationToken ct = default)
        {
            await dbContext.Database.MigrateAsync(ct);

            await SeedBrandsAsync(ct);
            await SeedTypesAsync(ct);
            await SeedProductsAsync(ct);
        }

        private async Task SeedBrandsAsync(CancellationToken ct)
        {
            if (await dbContext.ProductBrands.AnyAsync(ct)) return;

            var brands = (await ReadAsync<LookupSeed>("brands.json", ct))
                .Select(b => new ProductBrand { Name = b.Name });

            dbContext.ProductBrands.AddRange(brands);
            await dbContext.SaveChangesAsync(ct);
        }

        private async Task SeedTypesAsync(CancellationToken ct)
        {
            if (await dbContext.ProductTypes.AnyAsync(ct)) return;

            var types = (await ReadAsync<LookupSeed>("types.json", ct))
                .Select(t => new ProductType { Name = t.Name });

            dbContext.ProductTypes.AddRange(types);
            await dbContext.SaveChangesAsync(ct);
        }

        private async Task SeedProductsAsync(CancellationToken ct)
        {
            if (await dbContext.Products.AnyAsync(ct)) return;

            var brandSeeds = await ReadAsync<LookupSeed>("brands.json", ct);
            var typeSeeds = await ReadAsync<LookupSeed>("types.json", ct);

            var brandsByName = await dbContext.ProductBrands.ToDictionaryAsync(b => b.Name, ct);
            var typesByName = await dbContext.ProductTypes.ToDictionaryAsync(t => t.Name, ct);

            var products = (await ReadAsync<ProductSeed>("products.json", ct))
                .Select(p => new Product
                {
                    Name = p.Name,
                    Description = p.Description,
                    PictureUrl = p.PictureUrl,
                    Price = p.Price,
                    Brand = brandsByName[brandSeeds[p.BrandId - 1].Name],
                    Type = typesByName[typeSeeds[p.TypeId - 1].Name]
                });

            dbContext.Products.AddRange(products);
            await dbContext.SaveChangesAsync(ct);
        }

        private static async Task<List<T>> ReadAsync<T>(string fileName, CancellationToken ct)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", fileName);
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct) ?? [];
        }
    }
}
