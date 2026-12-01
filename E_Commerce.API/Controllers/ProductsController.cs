using E_Commerce.API.Models;
using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.API.Controllers
{
    /// <summary>
    /// Provides endpoints for retrieving products, brands, and product types.
    /// </summary>
    public class ProductsController(IProductService productService) : ApiControllerBase
    {
        /// <summary>
        /// Retrieves all products.
        /// </summary>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>A unified response containing the products.</returns>
        /// <response code="200">Products retrieved successfully.</response>
        /// <response code="500">An unexpected server error occurred.</response>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProductDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProductDto>>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<IEnumerable<ProductDto>>>> GetAllProducts(
            CancellationToken ct)
                => ToActionResult(
                    await productService.GetAllAsync(ct),
                    "Products retrieved successfully.");

        /// <summary>
        /// Retrieves a product by its ID.
        /// </summary>
        /// <param name="id">The unique identifier of the product.</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>A unified response containing the requested product.</returns>
        /// <response code="200">Product retrieved successfully.</response>
        /// <response code="404">The product was not found.</response>
        /// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(Guid id,
            CancellationToken ct)
                => ToActionResult(
                    await productService.GetByIdAsync(id, ct),
                    "Product retrieved successfully.");

        /// <summary>
        /// Retrieves all available product brands.
        /// </summary>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>A unified response containing the product brands.</returns>
        /// <response code="200">Brands retrieved successfully.</response>
        /// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("brands")]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<BrandDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<BrandDto>>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<IEnumerable<BrandDto>>>> GetAllBrands(
            CancellationToken ct)
                => ToActionResult(
                    await productService.GetAllBrandsAsync(ct),
                    "Brands retrieved successfully.");

        /// <summary>
        /// Retrieves all available product types.
        /// </summary>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>A unified response containing the product types.</returns>
        /// <response code="200">Types retrieved successfully.</response>
        /// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("types")]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<TypeDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<TypeDto>>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<IEnumerable<TypeDto>>>> GetAllTypes(
            CancellationToken ct)
                => ToActionResult(
                    await productService.GetAllTypesAsync(ct),
                    "Types retrieved successfully.");
    }
}
