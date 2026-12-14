namespace E_Commerce.Domain.Baskets;

/// <summary>
/// Basket storage. It is an interface in Domain so the storage (Redis today) can change
/// without touching the service. A basket is one document with an expiry, not rows in SQL.
/// </summary>
public interface IBasketRepository
{
    /// <summary>The basket, or <c>null</c> if it does not exist or has expired.</summary>
    Task<CustomerBasket?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Stores the basket, replacing any existing one, and restarts its expiry.</summary>
    Task SaveAsync(CustomerBasket basket, TimeSpan timeToLive, CancellationToken ct = default);

    /// <summary><c>true</c> if a basket was deleted, <c>false</c> if there was none.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
