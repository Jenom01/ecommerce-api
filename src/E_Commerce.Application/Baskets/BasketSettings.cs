namespace E_Commerce.Application.Baskets;

/// <summary>
/// Basket lifetimes. A user's basket lives longer than a guest's.
/// </summary>
internal sealed record BasketSettings(TimeSpan GuestTimeToLive, TimeSpan UserTimeToLive);