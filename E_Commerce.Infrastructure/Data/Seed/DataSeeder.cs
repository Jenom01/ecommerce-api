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

            if (await dbContext.Products.AnyAsync(ct)
            || await dbContext.ProductBrands.AnyAsync(ct)
            || await dbContext.ProductTypes.AnyAsync(ct))
                return;

            var brands = (await ReadAsync<LookupSeed>("brands.json", ct))
                .Select(b => new ProductBrand { Name = b.Name }).ToList();

            var types = (await ReadAsync<LookupSeed>("types.json", ct))
                .Select(t => new ProductType { Name = t.Name }).ToList();

            var products = (await ReadAsync<ProductSeed>("products.json", ct))
                .Select(p => new Product
                {
                    Name = p.Name,
                    Description = p.Description,
                    PictureUrl = p.PictureUrl,
                    Price = p.Price,
                    Brand = brands[p.BrandId - 1],
                    Type = types[p.TypeId - 1]
                }).ToList();

            dbContext.ProductBrands.AddRange(brands);
            dbContext.ProductTypes.AddRange(types);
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
