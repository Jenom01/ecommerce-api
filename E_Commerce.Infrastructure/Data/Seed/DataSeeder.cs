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

            var brandSeeds = await ReadAsync<LookupSeed>("brands.json", ct);
            var typeSeeds = await ReadAsync<LookupSeed>("types.json", ct);

            await SeedBrandsAsync(brandSeeds, ct);
            await SeedTypesAsync(typeSeeds, ct);
            await SeedProductsAsync(brandSeeds, typeSeeds, ct);
        }

        private async Task SeedBrandsAsync(List<LookupSeed> seeds, CancellationToken ct)
        {
            if (await dbContext.ProductBrands.IgnoreQueryFilters().AnyAsync(ct)) return;

            dbContext.ProductBrands.AddRange(seeds.Select(s => ProductBrand.Create(s.Name)));
            await dbContext.SaveChangesAsync(ct);
        }

        private async Task SeedTypesAsync(List<LookupSeed> seeds, CancellationToken ct)
        {
            if (await dbContext.ProductTypes.IgnoreQueryFilters().AnyAsync(ct)) return;

            dbContext.ProductTypes.AddRange(seeds.Select(s => ProductType.Create(s.Name)));
            await dbContext.SaveChangesAsync(ct);
        }

        private async Task SeedProductsAsync(List<LookupSeed> brandSeeds,
            List<LookupSeed> typeSeeds, CancellationToken ct)
        {
            if (await dbContext.Products.IgnoreQueryFilters().AnyAsync(ct)) return;

            var brandIds = await dbContext.ProductBrands
                .Select(b => new { b.Name, b.Id })
                .ToDictionaryAsync(b => b.Name, b => b.Id, ct);

            var typeIds = await dbContext.ProductTypes
                .Select(t => new { t.Name, t.Id })
                .ToDictionaryAsync(t => t.Name, t => t.Id, ct);

            var products = (await ReadAsync<ProductSeed>("products.json", ct))
                .Select(p => Product.Create(p.Name, p.Description, p.PictureUrl, p.Price,
                    GetLookupId(brandIds, brandSeeds, p.BrandId, "brand"),
                    GetLookupId(typeIds, typeSeeds, p.TypeId, "type")));

            dbContext.Products.AddRange(products);
            await dbContext.SaveChangesAsync(ct);
        }

        private static Guid GetLookupId(Dictionary<string, Guid> idsByName,
        List<LookupSeed> seeds, int position, string entityName)
        {
            if (position < 1 || position > seeds.Count)
                throw new InvalidOperationException(
                    $"Invalid {entityName} ID '{position}' in seed data.");

            var name = seeds[position - 1].Name;

            if (!idsByName.TryGetValue(name, out var id))
                throw new InvalidOperationException(
                    $"{entityName} '{name}' was not found in the database.");

            return id;
        }

        private static async Task<List<T>> ReadAsync<T>(string fileName, CancellationToken ct)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", fileName);
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct) ?? [];
        }
    }
}
