namespace E_Commerce.API.Endpoints.Orders;

//internal sealed class OrderEndpoint : IEndpoint
//{
//    public void MapEndpoint(IEndpointRouteBuilder app)
//    {
//        var group = app.MapGroup("orders").WithTags("orders").RequireAuthorization().NoStore();

//        group.MapPost(string.Empty, CreateOrder);
//    }

//    private static async Task<IResult> CreateOrder(CreateOrderRequest request,
//        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
//        ClaimsPrincipal user, IOrderService service, CancellationToken ct)
//            => (await service.CreateAsync(user.GetUserId(), idempotencyKey, request, ct))
//                    .ToApiResult("Order created successfully.");
//}
