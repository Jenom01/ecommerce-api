using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.API.Controllers
{
    public class ProductsController(IProductService productService) : ApiControllerBase
    {
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ProductDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetAllProducts(CancellationToken ct)
        => ToActionResult(await productService.GetAllAsync(ct));

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ProductDto>> GetProduct(Guid id, CancellationToken ct)
            => ToActionResult(await productService.GetByIdAsync(id, ct));

        [HttpGet("brands")]
        [ProducesResponseType(typeof(IEnumerable<BrandDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<BrandDto>>> GetAllBrands(CancellationToken ct)
            => ToActionResult(await productService.GetAllBrandsAsync(ct));

        [HttpGet("types")]
        [ProducesResponseType(typeof(IEnumerable<TypeDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<TypeDto>>> GetAllTypes(CancellationToken ct)
            => ToActionResult(await productService.GetAllTypesAsync(ct));
    }
}
