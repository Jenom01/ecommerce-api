using E_Commerce.Application.Baskets.Dtos;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products;
using E_Commerce.Domain.Baskets;

namespace E_Commerce.Application.Baskets;

/// <summary>
/// Basket rules: limits, duplicates, and product details. The client sends only product ids and
/// quantities; name and price are read from the catalog here, so a client cannot choose its own price.
/// </summary>
internal sealed class BasketService(IBasketRepository baskets, IProductLookup products,
    BasketSettings settings) : IBasketService
{
    // Business limits. They keep a basket small and bound what a client can store in Redis.
    private const int MaxItems = 5;
    private const int MaxQuantity = 10;

    public async Task<Result<BasketDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var basket = await baskets.GetAsync(id, ct);
        return ToDto(basket ?? new CustomerBasket(id, []));
    }

    public async Task<Result<BasketDto>> UpdateAsync(Guid id, UpdateBasketRequest request, CancellationToken ct = default)
    {
        if (request.Items is null) return BasketErrors.ItemsRequired;
        if (request.Items.Count > MaxItems) return BasketErrors.TooManyItems(MaxItems);

        if (request.Items.Any(i => i.Quantity is < 1 or > MaxQuantity))
            return BasketErrors.InvalidQuantity(MaxQuantity);

        if (request.Items.Select(i => i.ProductId).Distinct().Count() != request.Items.Count)
            return BasketErrors.DuplicateProduct;

        var items = new List<BasketItem>(request.Items.Count);

        // Sequential on purpose: the list is at most MaxItems long, and the lookups are usually cache hits.
        foreach (var requested in request.Items)
        {
            var product = await products.FindAsync(requested.ProductId, ct);

            if (product is null) return BasketErrors.ProductNotFound(requested.ProductId);

            items.Add(new BasketItem(
                product.Id, product.Name, product.PictureUrl, product.Price, requested.Quantity));
        }

        var basket = new CustomerBasket(id, items);
        await baskets.SaveAsync(basket, settings.TimeToLive, ct);
        return ToDto(basket);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        // Delete says 404 when there was nothing to delete; Get returns an empty basket instead.
        if (await baskets.DeleteAsync(id, ct)) return new Success();
        return BasketErrors.NotFound;
    }

    private static BasketDto ToDto(CustomerBasket basket)
        => new(basket.Id, basket.Items.Select(i =>
            new BasketItemDto(i.ProductId, i.Name, i.PictureUrl, i.Price, i.Quantity)).ToList());
}
