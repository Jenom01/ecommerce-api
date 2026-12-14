using E_Commerce.API.Responses;
using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Dtos;

namespace E_Commerce.API.Endpoints.Products;

/// <summary>
/// Product routes. Handlers are static methods because they need no instance state;
/// everything they use arrives as parameters (injected services, route and query values).
/// </summary>
internal sealed class ProductEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("products").WithTags("products");

        // CacheOutput("Catalog") stores the finished response for 60 seconds. Responses are public catalog data, so sharing them is safe.
        group.MapGet("", GetProducts)
            .CacheOutput("Catalog")
            .WithSummary("Retrieves a page of products. " +
                "Filter with brandId, typeId, search, minPrice and maxPrice. " +
                "Sort with sort=nameAsc, nameDesc, priceAsc, priceDesc.")
            .Produces<SuccessResponse<IReadOnlyList<ProductDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet("{id:guid}", GetProduct)
            .CacheOutput("Catalog")
            .WithSummary("Retrieves a product by its ID.")
            .Produces<SuccessResponse<ProductDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet("brands", GetBrands)
            .CacheOutput("Catalog")
            .WithSummary("Retrieves all product brands.")
            .Produces<SuccessResponse<IReadOnlyList<ProductBrandDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet("types", GetTypes)
            .CacheOutput("Catalog")
            .WithSummary("Retrieves all product types.")
            .Produces<SuccessResponse<IReadOnlyList<ProductTypeDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    // [AsParameters] binds the whole query string into ProductQuery.
    private static async Task<IResult> GetProducts([AsParameters] ProductQuery query,
        IProductService service, CancellationToken ct)
            => (await service.GetAllAsync(query, ct)).ToApiResult("Products retrieved successfully.");

    private static async Task<IResult> GetProduct(Guid id, IProductService service, CancellationToken ct)
        => (await service.GetByIdAsync(id, ct)).ToApiResult("Product retrieved successfully.");

    private static async Task<IResult> GetBrands(IProductService service, CancellationToken ct)
        => (await service.GetAllBrandsAsync(ct)).ToApiResult("Brands retrieved successfully.");

    private static async Task<IResult> GetTypes(IProductService service, CancellationToken ct)
        => (await service.GetAllTypesAsync(ct)).ToApiResult("Types retrieved successfully.");
}
