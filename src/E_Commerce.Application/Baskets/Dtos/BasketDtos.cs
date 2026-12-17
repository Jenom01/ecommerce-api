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

/// <summary>Which guest basket to merge into the logged-in user's basket.</summary>
public sealed record MergeBasketRequest(Guid GuestBasketId);

/// <summary>
/// The user's basket after the merge, plus the products that could not be merged: they no longer
/// exist, or the basket was already full. The client can tell the user about them.
/// </summary>
public sealed record MergeBasketResponse(BasketDto Basket, IReadOnlyList<Guid> LeftOutProductIds);