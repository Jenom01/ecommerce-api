using E_Commerce.Application.Orders.Dtos;
using E_Commerce.Domain.Orders;
using System.Linq.Expressions;

namespace E_Commerce.Application.Orders.Projections;

/// <summary>
/// The one place that turns an order into its DTOs. They are expressions, not methods, so EF Core translates
/// them into SQL and reads only the needed columns. <see cref="ToDtoInMemory"/> is the same expression compiled,
/// used for an order that was just created in memory, so the reply of "create" and of "read" can never differ.
/// </summary>
internal static class OrderProjections
{
    public static readonly Expression<Func<Order, OrderDto>> ToDto = o => new OrderDto(
        o.Id, o.CreatedAt, o.Status,
        new OrderAddressDto(o.ShippingAddress.FirstName, o.ShippingAddress.LastName,
            o.ShippingAddress.Street, o.ShippingAddress.City, o.ShippingAddress.Country),
        o.DeliveryMethodName, o.DeliveryCost,
        o.Items.OrderBy(i => i.ProductName).ThenBy(i => i.Id)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.PictureUrl, i.UnitPrice, i.Quantity))
            .ToList(),
        o.SubTotal);

    /// <summary>
    /// The same mapping as <see cref="ToDto"/>, compiled once for objects that are already in memory.
    /// </summary>
    public static readonly Func<Order, OrderDto> ToDtoInMemory = ToDto.Compile();

    public static readonly Expression<Func<Order, OrderSummaryDto>> ToSummary = o => new OrderSummaryDto(
        o.Id, o.CreatedAt, o.Status, o.Items.Count(), o.SubTotal + o.DeliveryCost);
}