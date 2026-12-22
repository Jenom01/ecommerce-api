using E_Commerce.Domain.Entities;
using E_Commerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace E_Commerce.Infrastructure.Data.Seed;

internal sealed class DataSeeder(StoreDbContext dbContext) : IDataSeeder
{
    private static readonly JsonSerializerOptions _jsonOptions
        = new() { PropertyNameCaseInsensitive = true };

    private sealed record LookupSeed(string Name);
    private sealed record ProductSeed(string Name, string Description, string PictureUrl,
        decimal Price, int BrandId, int TypeId);
    private sealed record DeliveryMethodSeed(string ShortName, string Description,
        string DeliveryTime, decimal Price);

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedBrandsAsync(ct);
        await SeedTypesAsync(ct);
        await SeedProductsAsync(ct);
        await SeedDeliveryMethodsAsync(ct);
    }

    private async Task SeedBrandsAsync(CancellationToken ct)
    {
        if (await dbContext.ProductBrands.IgnoreQueryFilters().AnyAsync(ct)) return;

        var seeds = await ReadAsync<LookupSeed>("brands.json", ct);
        dbContext.ProductBrands.AddRange(seeds.Select(s => ProductBrand.Create(s.Name)));
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task SeedTypesAsync(CancellationToken ct)
    {
        if (await dbContext.ProductTypes.IgnoreQueryFilters().AnyAsync(ct)) return;

        var seeds = await ReadAsync<LookupSeed>("types.json", ct);
        dbContext.ProductTypes.AddRange(seeds.Select(s => ProductType.Create(s.Name)));
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task SeedProductsAsync(CancellationToken ct)
    {
        if (await dbContext.Products.IgnoreQueryFilters().AnyAsync(ct)) return;

        var brandSeeds = await ReadAsync<LookupSeed>("brands.json", ct);
        var typeSeeds = await ReadAsync<LookupSeed>("types.json", ct);
        var productSeeds = await ReadAsync<ProductSeed>("products.json", ct);

        var brandIds = await dbContext.ProductBrands
            .Select(b => new { b.Name, b.Id })
            .ToDictionaryAsync(b => b.Name, b => b.Id, ct);

        var typeIds = await dbContext.ProductTypes
            .Select(t => new { t.Name, t.Id })
            .ToDictionaryAsync(t => t.Name, t => t.Id, ct);

        dbContext.Products.AddRange(productSeeds.Select(p => Product.Create(
            p.Name, p.Description, p.PictureUrl, p.Price,
            GetLookupId(brandIds, brandSeeds, p.BrandId, "brand"),
            GetLookupId(typeIds, typeSeeds, p.TypeId, "type"))));

        await dbContext.SaveChangesAsync(ct);
    }

    private async Task SeedDeliveryMethodsAsync(CancellationToken ct)
    {
        if (await dbContext.DeliveryMethods.IgnoreQueryFilters().AnyAsync(ct)) return;

        var seeds = await ReadAsync<DeliveryMethodSeed>("delivery.json", ct);

        dbContext.DeliveryMethods.AddRange(seeds.Select(s => DeliveryMethod.Create(s.ShortName,
            s.Description, s.DeliveryTime, s.Price)));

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
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, _jsonOptions, ct) ?? [];
    }
}
