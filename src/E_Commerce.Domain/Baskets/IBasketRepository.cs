namespace E_Commerce.Domain.Baskets;

/// <summary>
/// Stores baskets. Separate from the unit of work: a basket lives in Redis, outside the SQL transaction.
/// </summary>
public interface IBasketRepository
{
    Task<CustomerBasket?> GetAsync(BasketKey key, CancellationToken ct = default);

    /// <summary>Saves the basket under the key and restarts its expiry.</summary>
    Task SaveAsync(BasketKey key, CustomerBasket basket, TimeSpan timeToLive, CancellationToken ct = default);

    /// <summary>True if a basket was deleted, false if there was none.</summary>
    Task<bool> DeleteAsync(BasketKey key, CancellationToken ct = default);

    /// <summary>
    /// Saves <paramref name="merged"/> under <paramref name="target"/> and deletes <paramref name="source"/>
    /// in one atomic step, but only while the source basket still exists. Returns false when it is already
    /// gone, which means another request merged it first and nothing was written.
    /// </summary>
    Task<bool> MergeAsync(BasketKey source, BasketKey target, CustomerBasket merged,
        TimeSpan timeToLive, CancellationToken ct = default);
}
