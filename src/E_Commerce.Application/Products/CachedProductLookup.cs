using E_Commerce.Application.Common.Caching;
using E_Commerce.Application.Products.Dtos;
using Microsoft.Extensions.Caching.Hybrid;

namespace E_Commerce.Application.Products;

internal sealed class CachedProductLookup(ProductLookup inner, HybridCache cache)
    : IProductLookup
{
    private static readonly HybridCacheEntryOptions _entryOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(10),          // L2 (Redis)
        LocalCacheExpiration = TimeSpan.FromMinutes(1)  // L1 (memory)
    };

    private static readonly string[] _tags = [CacheTags.Catalog];

    public async Task<ProductDto?> FindAsync(Guid id, CancellationToken ct = default)
    {
        var key = $"product:{id:N}";

        var product = await cache.GetOrCreateAsync<(ProductLookup Inner, Guid Id), ProductDto?>(
            key,
            (inner, id),
            static (state, token) =>
                new ValueTask<ProductDto?>(state.Inner.FindAsync(state.Id, token)),
            _entryOptions,
            _tags,
            ct);

        if (product is null) await cache.RemoveAsync(key, ct);

        return product;
    }
}
