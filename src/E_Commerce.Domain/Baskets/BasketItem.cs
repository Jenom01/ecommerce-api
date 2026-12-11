namespace E_Commerce.Domain.Baskets;

/// <summary>One product in a basket, with the details as they were when it was added.</summary>
public sealed record BasketItem(
    Guid ProductId, string Name, string PictureUrl, decimal Price, int Quantity);
