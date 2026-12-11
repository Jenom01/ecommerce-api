namespace E_Commerce.Domain.Baskets;

/// <summary>A customer's basket. It is stored as one document, not as table rows.</summary>
public sealed record CustomerBasket(Guid Id, IReadOnlyList<BasketItem> Items);
