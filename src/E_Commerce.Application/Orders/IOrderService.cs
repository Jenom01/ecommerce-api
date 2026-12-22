using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Orders.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Orders;

/// <summary>
/// The order use cases the API calls. Public so the API project can depend on it; the implementation is internal.
/// Every method that touches an order takes the user's id from the token, never from the request.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Turns the user's basket into an order. Safe to repeat: the same <paramref name="idempotencyKey"/>
    /// always returns the same order.
    /// </summary>
    Task<Result<OrderDto>> CreateAsync(Guid userId, Guid? idempotencyKey, CreateOrderRequest request,
        CancellationToken ct = default);

    /// <summary>One page of the user's orders, newest first.</summary>
    Task<Result<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(Guid userId, OrderListQuery query,
        CancellationToken ct = default);

    /// <summary>
    /// One of the user's orders. An order of somebody else is reported as not found.
    /// </summary>
    Task<Result<OrderDto>> GetByIdAsync(Guid userId, Guid orderId, CancellationToken ct = default);

    /// <summary>The delivery options a customer can choose from.</summary>
    Task<Result<IReadOnlyList<DeliveryMethodDto>>> GetDeliveryMethodsAsync(CancellationToken ct = default);
}