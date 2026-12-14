namespace E_Commerce.Application.Baskets.Dtos;

/// <summary>One item the client wants in the basket. Name and price come from the catalog.</summary>
public sealed record BasketItemRequest(Guid ProductId, int Quantity);

/// <summary>The full contents of the basket. It replaces whatever was stored.</summary>
public sealed record UpdateBasketRequest(IReadOnlyList<BasketItemRequest> Items);

public sealed record BasketItemDto(
    Guid ProductId, string Name, string PictureUrl, decimal Price, int Quantity);

/// <summary>
/// A basket as the API returns it. Totals are computed here, not stored.
/// </summary>
public sealed record BasketDto(Guid Id, IReadOnlyList<BasketItemDto> Items)
{
    public decimal SubTotal => Items.Sum(i => i.Price * i.Quantity);
    public int TotalQuantity => Items.Sum(i => i.Quantity);
}
