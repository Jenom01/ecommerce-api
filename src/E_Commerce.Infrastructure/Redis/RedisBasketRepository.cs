using E_Commerce.Domain.Baskets;
using StackExchange.Redis;
using System.Text.Json;

namespace E_Commerce.Infrastructure.Redis;

/// <summary>
/// Stores each basket as one JSON string under <c>basket:{id}</c> with an expiry.
/// One key per basket makes read, replace and delete a single Redis command each.
/// </summary>
internal sealed class RedisBasketRepository(IConnectionMultiplexer redis) : IBasketRepository
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private IDatabase Database => redis.GetDatabase();

    // The only place that builds a Redis key, so read, save, delete and merge can never disagree.
    // The kind is part of the key, so a guest id and a user id can never reach the same basket.
    private static RedisKey KeyOf(BasketKey key) => key switch
    {
        GuestBasketKey guest => $"basket:guest:{guest.BasketId:N}",
        UserBasketKey user => $"basket:user:{user.UserId:N}"
    };

    public async Task<CustomerBasket?> GetAsync(BasketKey key, CancellationToken ct = default)
    {
        var json = await Database.StringGetAsync(KeyOf(key)).WaitAsync(ct);

        return json.IsNullOrEmpty
            ? null
            : JsonSerializer.Deserialize<CustomerBasket>(json.ToString(), _jsonOptions);
    }

    public async Task SaveAsync(BasketKey key, CustomerBasket basket, TimeSpan timeToLive,
        CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(basket, _jsonOptions);
        // Writing with a time to live also restarts the expiry, so an active basket does not expire.
        await Database.StringSetAsync(KeyOf(key), json, timeToLive).WaitAsync(ct);
    }

    public async Task<bool> DeleteAsync(BasketKey key, CancellationToken ct = default)
        => await Database.KeyDeleteAsync(KeyOf(key)).WaitAsync(ct);

    public async Task<bool> MergeAsync(BasketKey source, BasketKey target, CustomerBasket merged,
        TimeSpan timeToLive, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(merged, _jsonOptions);

        // A Redis transaction (MULTI/EXEC): the queued commands run together or not at all.
        var transaction = Database.CreateTransaction();

        // The condition is the guard against a double merge. If the guest basket is already gone
        // (a retry, a double click, a second tab), the whole transaction is skipped.
        transaction.AddCondition(Condition.KeyExists(KeyOf(source)));

        var save = transaction.StringSetAsync(KeyOf(target), json, timeToLive);
        var delete = transaction.KeyDeleteAsync(KeyOf(source));

        var committed = await transaction.ExecuteAsync().WaitAsync(ct);

        if (committed) await Task.WhenAll(save, delete);

        return committed;
    }
}
