using E_Commerce.Domain.Baskets;
using StackExchange.Redis;
using System.Text.Json;

namespace E_Commerce.Infrastructure.Redis;

internal sealed class RedisBasketRepository(IConnectionMultiplexer redis) : IBasketRepository
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private IDatabase Database => redis.GetDatabase();

    private static RedisKey KeyOf(Guid id) => $"basket:{id:N}";

    public async Task<CustomerBasket?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var json = await Database.StringGetAsync(KeyOf(id)).WaitAsync(ct);

        return json.IsNullOrEmpty
            ? null
            : JsonSerializer.Deserialize<CustomerBasket>(json.ToString(), _jsonOptions);
    }

    public async Task SaveAsync(CustomerBasket basket, TimeSpan timeToLive, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(basket, _jsonOptions);
        await Database.StringSetAsync(KeyOf(basket.Id), json, timeToLive).WaitAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await Database.KeyDeleteAsync(KeyOf(id)).WaitAsync(ct);
}
