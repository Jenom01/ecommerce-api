using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure.Caching;

/// <summary>
/// Registers HybridCache and its Redis second level. Internal: only <c>AddInfrastructure</c> calls it.
/// </summary>
internal static class CachingServiceCollectionExtensions
{
    public static IServiceCollection AddCaching(this IServiceCollection services)
    {
        // Redis as the shared L2 cache. The instance name prefixes every key, so this app does not mix with others on the same Redis.
        services.AddStackExchangeRedisCache(options => options.InstanceName = "ecommerce:");
        // Reuse the one shared connection instead of letting the cache open its own.
        services.AddOptions<RedisCacheOptions>()
            .Configure<IConnectionMultiplexer>((options, multiplexer) =>
                options.ConnectionMultiplexerFactory = () => Task.FromResult(multiplexer));

        // HybridCache = memory (L1) + distributed cache (L2). It also stops several requests for the same key
        // from all going to the database at once. Payloads over 64 KB are not cached, which keeps big values out of Redis.
        services.AddHybridCache(options => options.MaximumPayloadBytes = 64 * 1024);

        return services;
    }
}
