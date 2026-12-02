using E_Commerce.API.Responses;
using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Dtos;

namespace E_Commerce.API.Endpoints.Products
{
    internal sealed class ProductEndpoints : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("products").WithTags("products");

            group.MapGet("", GetProducts)
            .WithSummary("Retrieves all products.")
            .Produces<SuccessResponse<IEnumerable<ProductDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

            group.MapGet("{id:guid}", GetProduct)
                .WithSummary("Retrieves a product by its ID.")
                .Produces<SuccessResponse<ProductDto>>()
                .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
                .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

            group.MapGet("brands", GetBrands)
                .WithSummary("Retrieves all product brands.")
                .Produces<SuccessResponse<IEnumerable<BrandDto>>>()
                .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

            group.MapGet("types", GetTypes)
                .WithSummary("Retrieves all product types.")
                .Produces<SuccessResponse<IEnumerable<TypeDto>>>()
                .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
        }

        private static async Task<IResult> GetProducts(IProductService service, CancellationToken ct)
            => (await service.GetAllAsync(ct)).ToApiResult("Products retrieved successfully.");

        private static async Task<IResult> GetProduct(Guid id, IProductService service, CancellationToken ct)
            => (await service.GetByIdAsync(id, ct)).ToApiResult("Product retrieved successfully.");

        private static async Task<IResult> GetBrands(IProductService service, CancellationToken ct)
            => (await service.GetAllBrandsAsync(ct)).ToApiResult("Brands retrieved successfully.");

        private static async Task<IResult> GetTypes(IProductService service, CancellationToken ct)
            => (await service.GetAllTypesAsync(ct)).ToApiResult("Types retrieved successfully.");
    }
}
