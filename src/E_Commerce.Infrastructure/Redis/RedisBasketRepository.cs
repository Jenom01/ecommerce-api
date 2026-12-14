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
    // Static: created once and reused, because options objects are costly to build.
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private IDatabase Database => redis.GetDatabase();

    // The only place that builds a key, so read, save and delete can never disagree.
    private static RedisKey KeyOf(Guid id) => $"basket:{id:N}";

    public async Task<CustomerBasket?> GetAsync(Guid id, CancellationToken ct = default)
    {
        // StackExchange.Redis methods take no CancellationToken. WaitAsync lets the caller stop waiting when the request is cancelled.
        var json = await Database.StringGetAsync(KeyOf(id)).WaitAsync(ct);

        return json.IsNullOrEmpty
            ? null
            : JsonSerializer.Deserialize<CustomerBasket>(json.ToString(), _jsonOptions);
    }

    public async Task SaveAsync(CustomerBasket basket, TimeSpan timeToLive, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(basket, _jsonOptions);
        // Writing with a time to live also restarts the expiry, so an active basket does not expire.
        await Database.StringSetAsync(KeyOf(basket.Id), json, timeToLive).WaitAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await Database.KeyDeleteAsync(KeyOf(id)).WaitAsync(ct);
}
