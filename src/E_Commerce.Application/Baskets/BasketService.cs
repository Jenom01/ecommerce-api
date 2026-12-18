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
    private const int MaxItems = 5;
    private const int MaxQuantity = 10;

    public async Task<Result<BasketDto>> GetAsync(BasketKey key, CancellationToken ct = default)
    {
        var basket = await baskets.GetAsync(key, ct);
        return ToDto(basket ?? new CustomerBasket(IdOf(key), []));
    }

    public async Task<Result<BasketDto>> UpdateAsync(BasketKey key, UpdateBasketRequest request,
        CancellationToken ct = default)
    {
        if (request.Items is null) return BasketErrors.ItemsRequired;
        if (request.Items.Count > MaxItems) return BasketErrors.TooManyItems(MaxItems);

        if (request.Items.Any(i => i.Quantity is < 1 or > MaxQuantity))
            return BasketErrors.InvalidQuantity(MaxQuantity);

        if (request.Items.Select(i => i.ProductId).Distinct().Count() != request.Items.Count)
            return BasketErrors.DuplicateProduct;

        var items = new List<BasketItem>(request.Items.Count);

        foreach (var requested in request.Items)
        {
            var product = await products.FindAsync(requested.ProductId, ct);
            if (product is null) return BasketErrors.ProductNotFound(requested.ProductId);

            items.Add(new BasketItem(
                product.Id, product.Name, product.PictureUrl, product.Price, requested.Quantity));
        }

        var basket = new CustomerBasket(IdOf(key), items);
        await baskets.SaveAsync(key, basket, TimeToLive(key), ct);
        return ToDto(basket);
    }

    public async Task<Result> DeleteAsync(BasketKey key, CancellationToken ct = default)
    {
        if (await baskets.DeleteAsync(key, ct)) return new Success();
        return BasketErrors.NotFound;
    }

    public async Task<Result<MergeBasketResponse>> MergeAsync(Guid userId, Guid guestBasketId,
        CancellationToken ct = default)
    {
        if (guestBasketId == Guid.Empty) return BasketErrors.GuestBasketRequired;

        var guestKey = new GuestBasketKey(guestBasketId);
        var userKey = new UserBasketKey(userId);

        var guest = await baskets.GetAsync(guestKey, ct);
        var account = await baskets.GetAsync(userKey, ct) ?? new CustomerBasket(userId, []);

        // Nothing to merge: the guest basket was never saved, has expired, is empty, or was merged already.
        if (guest is null || guest.Items.Count == 0)
            return new MergeBasketResponse(ToDto(account), []);

        // 1. Total quantity per product. The account's products come first and keep their place;
        //    the same product adds up (capped); a new product goes at the end.
        var order = account.Items.Select(i => i.ProductId).ToList();
        var quantities = account.Items.ToDictionary(i => i.ProductId, i => i.Quantity);

        foreach (var item in guest.Items)
        {
            if (quantities.TryGetValue(item.ProductId, out var current))
            {
                quantities[item.ProductId] = Math.Min(current + item.Quantity, MaxQuantity);
            }
            else
            {
                quantities[item.ProductId] = item.Quantity;
                order.Add(item.ProductId);
            }
        }

        // 2. Build the lines from the catalog, so every price is current. A product that no longer
        //    exists, or one past the limit of MaxItems, is left out and reported, not an error.
        //    Sequential on purpose, like UpdateAsync: one scoped DbContext, usually cache hits.
        var items = new List<BasketItem>(MaxItems);
        var leftOut = new List<Guid>();

        foreach (var productId in order)
        {
            var product = items.Count < MaxItems ? await products.FindAsync(productId, ct) : null;

            if (product is null)
            {
                leftOut.Add(productId);
                continue;
            }

            items.Add(new BasketItem(
                product.Id, product.Name, product.PictureUrl, product.Price, quantities[productId]));
        }

        // 3. Save the user basket and delete the guest basket in one atomic step.
        var merged = new CustomerBasket(userId, items);
        var written = await baskets.MergeAsync(guestKey, userKey, merged, settings.UserTimeToLive, ct);

        // false: another request merged this guest basket first. Return what the account holds now.
        if (!written)
            return new MergeBasketResponse(ToDto(await baskets.GetAsync(userKey, ct) ?? account), []);

        return new MergeBasketResponse(ToDto(merged), leftOut);
    }

    private TimeSpan TimeToLive(BasketKey key) => key switch
    {
        GuestBasketKey => settings.GuestTimeToLive,
        UserBasketKey => settings.UserTimeToLive
    };

    private static Guid IdOf(BasketKey key) => key switch
    {
        GuestBasketKey guest => guest.BasketId,
        UserBasketKey user => user.UserId
    };

    private static BasketDto ToDto(CustomerBasket basket)
        => new(basket.Id, basket.Items.Select(i =>
            new BasketItemDto(i.ProductId, i.Name, i.PictureUrl, i.Price, i.Quantity)).ToList());
}
