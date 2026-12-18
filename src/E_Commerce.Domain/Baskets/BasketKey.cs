namespace E_Commerce.Domain.Baskets;

/// <summary>A guest's basket, addressed by the Guid the client made up.</summary>
public sealed record GuestBasketKey(Guid BasketId);

/// <summary>A logged-in user's basket, addressed by the user's id.</summary>
public sealed record UserBasketKey(Guid UserId);

/// <summary>
/// Whose basket is meant: exactly one of a guest's or a user's. A union, so every switch over it
/// must handle both cases, and the compiler reports the ones that do not. Each case is stored under
/// a different Redis key, so a guest who sends a user's id reaches an empty guest basket and never
/// that user's basket.
/// </summary>
public union BasketKey(GuestBasketKey, UserBasketKey);
