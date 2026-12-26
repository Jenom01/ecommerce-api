using E_Commerce.API.Authentication;
using E_Commerce.API.Filters;
using E_Commerce.API.Responses;
using E_Commerce.Application.Baskets;
using E_Commerce.Application.Baskets.Dtos;
using E_Commerce.Application.Common.Results;
using E_Commerce.Domain.Baskets;
using System.Security.Claims;

namespace E_Commerce.API.Endpoints.Baskets;

/// <summary>
/// Basket routes. They are not output cached: a basket belongs to one customer and changes often.
/// </summary>
internal sealed class BasketEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("baskets").WithTags("baskets").NoStore();

        group.MapGet("{id:guid}", GetGuestBasket)
            .WithSummary("Retrieves a guest basket. A basket that does not exist yet comes back empty.")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapPut("{id:guid}", UpdateGuestBasket)
            .WithSummary("Replaces the contents of a guest basket.")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapDelete("{id:guid}", DeleteGuestBasket)
            .WithSummary("Deletes a guest basket.")
            .Produces<SuccessResponse<Success>>()
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        var mine = group.MapGroup("me").RequireAuthorization();

        mine.MapGet(string.Empty, GetMyBasket)
            .WithSummary("Retrieves the logged-in user's basket (empty if none).")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        mine.MapPut(string.Empty, UpdateMyBasket)
            .WithSummary("Replaces the contents of the logged-in user's basket.")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        mine.MapDelete(string.Empty, DeleteMyBasket)
            .WithSummary("Deletes the logged-in user's basket.")
            .Produces<SuccessResponse<Success>>()
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        mine.MapPost("merge", MergeGuestBasket)
            .WithSummary("Moves a guest basket into the logged-in user's basket. Safe to call again.")
            .Produces<SuccessResponse<MergeBasketResponse>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetGuestBasket(Guid id, IBasketService service,
        CancellationToken ct)
            => (await service.GetAsync(new GuestBasketKey(id), ct))
                .ToApiResult("Basket retrieved successfully.");

    private static async Task<IResult> UpdateGuestBasket(Guid id, UpdateBasketRequest request,
        IBasketService service, CancellationToken ct)
            => (await service.UpdateAsync(new GuestBasketKey(id), request, ct))
                .ToApiResult("Basket updated successfully.");

    private static async Task<IResult> DeleteGuestBasket(Guid id, IBasketService service,
        CancellationToken ct)
            => (await service.DeleteAsync(new GuestBasketKey(id), ct))
                .ToApiResult("Basket deleted successfully.");

    private static async Task<IResult> GetMyBasket(ClaimsPrincipal user, IBasketService service,
        CancellationToken ct)
            => (await service.GetAsync(new UserBasketKey(user.GetUserId()), ct))
                .ToApiResult("Basket retrieved successfully.");

    private static async Task<IResult> UpdateMyBasket(UpdateBasketRequest request, ClaimsPrincipal user,
        IBasketService service, CancellationToken ct)
            => (await service.UpdateAsync(new UserBasketKey(user.GetUserId()), request, ct))
                .ToApiResult("Basket updated successfully.");

    private static async Task<IResult> DeleteMyBasket(ClaimsPrincipal user, IBasketService service,
        CancellationToken ct)
            => (await service.DeleteAsync(new UserBasketKey(user.GetUserId()), ct))
                .ToApiResult("Basket deleted successfully.");

    private static async Task<IResult> MergeGuestBasket(MergeBasketRequest request, ClaimsPrincipal user,
        IBasketService service, CancellationToken ct)
            => (await service.MergeAsync(user.GetUserId(), request.GuestBasketId, ct))
                .ToApiResult("Baskets merged successfully.");
}
