using E_Commerce.Application.Common.Caching;
using E_Commerce.Application.Products.Dtos;
using Microsoft.Extensions.Caching.Hybrid;

namespace E_Commerce.Application.Products;

/// <summary>
/// Decorator: the same <see cref="IProductLookup"/> contract, with a cache in front of the database.
/// It is a separate class so <see cref="ProductLookup"/> stays plain and caching can be removed
/// by changing one DI line. The basket calls this for every item, so repeated reads should not hit SQL.
/// HybridCache keeps a small in-memory copy (L1) in front of Redis (L2), so the common case
/// costs no network call and all servers still share the Redis copy.
/// </summary>
internal sealed class CachedProductLookup(ProductLookup inner, HybridCache cache)
    : IProductLookup
{
    // Static: the same options for every call, created once.
    private static readonly HybridCacheEntryOptions _entryOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(10),          // L2 (Redis)
        LocalCacheExpiration = TimeSpan.FromMinutes(1)  // L1 (memory)
    };

    // Tag for the whole catalog, so one call can remove every cached product when the catalog changes.
    private static readonly string[] _tags = [CacheTags.Catalog];

    public async Task<ProductDto?> FindAsync(Guid id, CancellationToken ct = default)
    {
        // One key per product. The format "N" has no dashes, which keeps the key short.
        var key = $"product:{id:N}";

        var product = await cache.GetOrCreateAsync<(ProductLookup Inner, Guid Id), ProductDto?>(
            key,
            (inner, id),
            // The lambda is static and gets its data through "state". It cannot capture variables, so no closure
            // object is allocated on each call, even when the value is already cached.
            static (state, token) =>
                new ValueTask<ProductDto?>(state.Inner.FindAsync(state.Id, token)),
            _entryOptions,
            _tags,
            ct);

        // Do not keep "not found" in the cache: a product added a moment later would stay invisible for the whole expiry.
        if (product is null) await cache.RemoveAsync(key, ct);

        return product;
    }
}
