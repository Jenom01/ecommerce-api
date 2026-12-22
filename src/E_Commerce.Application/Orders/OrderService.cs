using E_Commerce.Application.Common.Pagination;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Orders.Dtos;
using E_Commerce.Application.Orders.Projections;
using E_Commerce.Application.Orders.Specifications;
using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Baskets;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using E_Commerce.Domain.Identity;
using E_Commerce.Domain.Orders;

namespace E_Commerce.Application.Orders;

/// <summary>
/// The order use cases. It owns the checkout rules: the order is built only from the user's own basket,
/// every price is checked against the catalog, and the same checkout can be repeated safely.
/// It never touches <c>DbContext</c> or Redis directly, only the ports (unit of work, basket repository,
/// identity service), so it stays independent of the infrastructure.
/// </summary>
internal sealed class OrderService(IUnitOfWork unitOfWork, IBasketRepository baskets,
    IIdentityService identity, PictureUrlSettings pictureUrl) : IOrderService
{
    // Same limit as the product list: a client cannot ask for the whole history in one call.
    private const int MaxPageSize = 10;

    public async Task<Result<OrderDto>> CreateAsync(Guid userId, Guid? idempotencyKey,
        CreateOrderRequest request, CancellationToken ct = default)
    {
        if (idempotencyKey is null || idempotencyKey == Guid.Empty) return OrderErrors.IdempotencyKeyRequired;
        if (request.DeliveryMethodId == Guid.Empty) return OrderErrors.DeliveryMethodRequired;

        var key = idempotencyKey.Value;
        var orders = unitOfWork.GetRepository<Order, Guid>();

        // 1. Retry of a checkout that already worked: answer with the same order, change nothing.
        var existing = await orders.GetAsync(new OrderByIdempotencyKeySpecification(userId, key), ct);
        if (existing is not null) return existing;

        // 2. The basket. Always the user's own, taken from the token, never from the request.
        var userKey = new UserBasketKey(userId);
        var basket = await baskets.GetAsync(userKey, ct);
        if (basket is null || basket.Items.Count == 0) return OrderErrors.BasketEmpty;

        // 3. The delivery address: the chosen one, or the default (the list comes default first).
        UserAddress? address;
        if (request.AddressId is { } addressId)
        {
            address = await identity.GetAddressAsync(userId, addressId, ct);
            if (address is null) return OrderErrors.AddressNotFound;
        }
        else
        {
            address = (await identity.GetAddressesAsync(userId, ct)).FirstOrDefault();
            if (address is null) return OrderErrors.AddressRequired;
        }

        // 4. The delivery method, with its current price.
        var delivery = await unitOfWork.GetRepository<DeliveryMethod, Guid>()
                    .GetAsync(new DeliveryMethodByIdSpecification(request.DeliveryMethodId), ct);
        if (delivery is null) return OrderErrors.DeliveryMethodNotFound;

        // 5. Real prices, one query, straight from the database (not the cached copy a basket was built from).
        var products = await unitOfWork.GetRepository<Product, Guid>().GetAllAsync(
            new ProductsByIdsSpecification(basket.Items.Select(i => i.ProductId), pictureUrl.BaseUrl), ct);
        var current = products.ToDictionary(p => p.Id);

        // 6. Compare. Any product that vanished or changed price stops the checkout: the customer must see the
        //    new price before paying it. The order lines are built from the catalog, never from the basket.
        var outdated = new List<string>();
        var lines = new List<OrderItem>(basket.Items.Count);

        foreach (var item in basket.Items)
        {
            if (!current.TryGetValue(item.ProductId, out var product) || product.Price != item.Price)
            {
                outdated.Add(item.Name);
                continue;
            }

            lines.Add(OrderItem.Create(product.Id, product.Name, product.PictureUrl, product.Price, item.Quantity));
        }

        if (outdated.Count > 0) return OrderErrors.BasketOutdated(outdated);

        // 7. Save. If an identical request won the race, the unique index rejects this one: return the winner.
        var order = Order.Create(userId, key, OrderAddress.From(address), delivery.Id, delivery.ShortName,
            delivery.Price, lines);
        orders.Add(order);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (UniqueConstraintViolationException)
        {
            var winner = await orders.GetAsync(new OrderByIdempotencyKeySpecification(userId, key), ct);
            if (winner is not null) return winner;
            throw;
        }

        // 8. The basket has become the order. If this delete fails the order still exists, and a retry with
        //    the same key returns it; the basket only stays until it is deleted or expires.
        await baskets.DeleteAsync(userKey, ct);

        return OrderProjections.ToDtoInMemory(order);
    }

    public async Task<Result<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(Guid userId, OrderListQuery query,
        CancellationToken ct = default)
    {
        if (PagingErrors.Validate(query.PageNumber, query.PageSize, MaxPageSize) is { } pagingError)
            return pagingError;

        var page = await unitOfWork.GetRepository<Order, Guid>()
                    .GetPagedAsync(new UserOrdersSpecification(userId, query.PageNumber, query.PageSize), ct);

        if (page.Items.Count == 0 && query.PageNumber > 1) return PagingErrors.PageOutOfRange;

        return page;
    }

    public async Task<Result<OrderDto>> GetByIdAsync(Guid userId, Guid orderId, CancellationToken ct = default)
    {
        var order = await unitOfWork.GetRepository<Order, Guid>()
                    .GetAsync(new OrderByIdSpecification(userId, orderId), ct);

        if (order is null) return OrderErrors.NotFound;
        return order;
    }

    public async Task<Result<IReadOnlyList<DeliveryMethodDto>>> GetDeliveryMethodsAsync(CancellationToken ct = default)
    {
        var methods = await unitOfWork.GetRepository<DeliveryMethod, Guid>()
                    .GetAllAsync(new DeliveryMethodsSpecification(), ct);

        return methods;
    }
}