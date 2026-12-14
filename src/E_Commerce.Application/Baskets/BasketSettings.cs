namespace E_Commerce.Application.Baskets;

/// <summary>
/// Basket settings read once from configuration. A record in DI, so the service needs no IConfiguration.
/// </summary>
internal sealed record BasketSettings(TimeSpan TimeToLive);