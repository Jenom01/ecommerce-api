using E_Commerce.Domain.Orders;

namespace E_Commerce.Application.Orders.Dtos;

/// <summary>
/// What a client sends to place an order. The basket and the owner are never sent: the order is made from the
/// logged-in user's own basket, so nobody can order someone else's basket.
/// </summary>
/// <param name="DeliveryMethodId">The chosen delivery method, from <c>GET /delivery-methods</c>.</param>
/// <param name="AddressId">
/// One of the user's saved addresses. If it is missing, the user's default address is used.
/// </param>
public sealed record CreateOrderRequest(Guid DeliveryMethodId, Guid? AddressId = null);

/// <summary>
/// The paging input of the "my orders" list. Same defaults as the product list.
/// </summary>
public sealed record OrderListQuery(int PageNumber = 1, int PageSize = 5);

/// <summary>A delivery option as the API returns it.</summary>
public sealed record DeliveryMethodDto(Guid Id, string ShortName, string Description,
    string DeliveryTime, decimal Price);

/// <summary>The delivery address of an order, as it was when the order was placed.</summary>
public sealed record OrderAddressDto(string FirstName, string LastName, string Street,
    string City, string Country);

/// <summary>
/// One line of an order, with the product details and price as they were at purchase time.
/// </summary>
public sealed record OrderItemDto(Guid ProductId, string ProductName, string PictureUrl,
    decimal UnitPrice, int Quantity)
{
    /// <summary>Unit price times quantity.</summary>
    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>
/// A full order, returned when it is created and when one order is read. The total is calculated here from the
/// two stored amounts, so it cannot disagree with them.
/// </summary>
public sealed record OrderDto(
    Guid Id, DateTimeOffset OrderDate, OrderStatus Status, OrderAddressDto ShippingAddress,
    string DeliveryMethod, decimal DeliveryCost, IReadOnlyList<OrderItemDto> Items,
    decimal SubTotal)
{
    public decimal Total => SubTotal + DeliveryCost;
}

/// <summary>
/// One row of the "my orders" list: just enough to draw the list, without the lines.
/// Read one order for the details.
/// </summary>
public sealed record OrderSummaryDto(Guid Id, DateTimeOffset OrderDate, OrderStatus Status,
    int ItemCount, decimal Total);