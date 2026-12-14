namespace E_Commerce.Application.Common.Caching;

/// <summary>
/// Names of cache tags. A tag groups entries so they can be removed together
/// without knowing their keys. Constants avoid typos between the cache policy and the code that clears it.
/// </summary>
public static class CacheTags
{
    /// <summary>Everything read from the product catalog.</summary>
    public const string Catalog = "catalog";
}
