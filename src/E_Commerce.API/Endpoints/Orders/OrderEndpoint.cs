using E_Commerce.API.Authentication;
using E_Commerce.API.Filters;
using E_Commerce.API.Responses;
using E_Commerce.Application.Orders;
using E_Commerce.Application.Orders.Dtos;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace E_Commerce.API.Endpoints.Orders;

/// <summary>
/// Order routes. Every route needs a login and is never cached: an order belongs to one customer.
/// The owner always comes from the token, so a user can only create and read their own orders.
/// </summary>
internal sealed class OrderEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("orders").WithTags("orders").RequireAuthorization().NoStore();

        group.MapPost(string.Empty, CreateOrder)
            .WithValidation<CreateOrderRequest>()
            .WithSummary("Turns the logged-in user's basket into an order. " +
                "Send a new Guid in the Idempotency-Key header for every checkout; " +
                "repeating the same key returns the same order.")
            .Produces<SuccessResponse<OrderDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet(string.Empty, GetMyOrders)
            .WithSummary("Retrieves a page of the logged-in user's orders, newest first.")
            .Produces<SuccessResponse<IReadOnlyList<OrderSummaryDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet("{id:guid}", GetOrder)
            .WithSummary("Retrieves one of the logged-in user's orders. " +
                "Someone else's order is reported as not found.")
            .Produces<SuccessResponse<OrderDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> CreateOrder(CreateOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        ClaimsPrincipal user, IOrderService service, CancellationToken ct)
            => (await service.CreateAsync(user.GetUserId(), idempotencyKey, request, ct))
                .ToApiResult("Order created successfully.");

    private static async Task<IResult> GetMyOrders([AsParameters] OrderListQuery query,
        ClaimsPrincipal user, IOrderService service, CancellationToken ct)
            => (await service.GetMyOrdersAsync(user.GetUserId(), query, ct))
                .ToApiResult("Orders retrieved successfully.");

    private static async Task<IResult> GetOrder(Guid id, ClaimsPrincipal user, IOrderService service,
        CancellationToken ct)
            => (await service.GetByIdAsync(user.GetUserId(), id, ct))
                .ToApiResult("Order retrieved successfully.");
}