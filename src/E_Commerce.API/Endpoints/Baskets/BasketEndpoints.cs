using E_Commerce.API.Responses;
using E_Commerce.Application.Baskets;
using E_Commerce.Application.Baskets.Dtos;
using E_Commerce.Application.Common.Results;

namespace E_Commerce.API.Endpoints.Baskets;

/// <summary>
/// Basket routes. They are not output cached: a basket belongs to one customer and changes often.
/// </summary>
internal sealed class BasketEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("baskets").WithTags("baskets");

        group.MapGet("{id:guid}", GetBasket)
            .WithSummary("Retrieves a basket. A basket that does not exist yet comes back empty.")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapPut("{id:guid}", UpdateBasket)
            .WithSummary("Replaces the contents of a basket.")
            .Produces<SuccessResponse<BasketDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapDelete("{id:guid}", DeleteBasket)
            .WithSummary("Deletes a basket.")
            .Produces<SuccessResponse<Success>>()
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetBasket(Guid id, IBasketService service,
        CancellationToken ct)
            => (await service.GetAsync(id, ct)).ToApiResult("Basket retrieved successfully.");

    private static async Task<IResult> UpdateBasket(Guid id, UpdateBasketRequest request,
        IBasketService service, CancellationToken ct)
            => (await service.UpdateAsync(id, request, ct)).ToApiResult("Basket updated successfully.");

    private static async Task<IResult> DeleteBasket(Guid id, IBasketService service,
        CancellationToken ct)
            => (await service.DeleteAsync(id, ct)).ToApiResult("Basket deleted successfully.");
}
