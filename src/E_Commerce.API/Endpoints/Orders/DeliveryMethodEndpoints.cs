using E_Commerce.API.Responses;
using E_Commerce.Application.Orders;
using E_Commerce.Application.Orders.Dtos;

namespace E_Commerce.API.Endpoints.Orders;

/// <summary>
/// The delivery options. Public (a customer sees the shipping price before logging in) and cached with the
/// "Catalog" policy, because the list is the same for everyone and rarely changes.
/// </summary>
internal sealed class DeliveryMethodEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("delivery-methods").WithTags("delivery-methods").CacheOutput("Catalog");

        group.MapGet(string.Empty, GetDeliveryMethods)
            .WithSummary("Retrieves the delivery methods, cheapest first.")
            .Produces<SuccessResponse<IReadOnlyList<DeliveryMethodDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetDeliveryMethods(IOrderService service, CancellationToken ct)
        => (await service.GetDeliveryMethodsAsync(ct)).ToApiResult("Delivery methods retrieved successfully.");
}
