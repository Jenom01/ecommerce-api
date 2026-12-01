using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.API.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController(IProductService productService) : ApiControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetAllProducts(CancellationToken ct)
        => ToActionResult(await productService.GetAllAsync(ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ProductDto>> GetProduct(Guid id, CancellationToken ct)
            => ToActionResult(await productService.GetByIdAsync(id, ct));

        [HttpGet("brands")]
        public async Task<ActionResult<IEnumerable<BrandDto>>> GetAllBrands(CancellationToken ct)
            => ToActionResult(await productService.GetAllBrandsAsync(ct));

        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<TypeDto>>> GetAllTypes(CancellationToken ct)
            => ToActionResult(await productService.GetAllTypesAsync(ct));
    }
}
