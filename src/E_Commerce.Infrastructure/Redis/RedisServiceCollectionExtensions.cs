using E_Commerce.Domain.Baskets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure.Redis;

/// <summary>
/// Registers the Redis connection and the basket repository.
/// </summary>
internal static class RedisServiceCollectionExtensions
{
    public static IServiceCollection AddRedis(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("ConnectionStrings:Redis is not configured.");

        // One shared connection for the whole app: it is thread-safe and expensive to create, so it is a singleton.
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(connectionString);
            // Start even if Redis is down and keep retrying in the background, instead of failing at startup.
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        // Singleton: it only holds the shared connection and no per-request state.
        services.AddSingleton<IBasketRepository, RedisBasketRepository>();
        return services;
    }
}
