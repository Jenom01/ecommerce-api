using E_Commerce.Application.DTOs;
using E_Commerce.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.API.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController(IProductService productService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetAllProducts(CancellationToken ct)
            => Ok(await productService.GetAllAsync(ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductDto>> GetProduct(int id, CancellationToken ct)
        {
            var product = await productService.GetByIdAsync(id, ct);
            return product is null ? NotFound() : Ok(product);
        }

        [HttpGet("brands")]
        public async Task<ActionResult<IEnumerable<BrandDto>>> GetAllBrands(CancellationToken ct)
        => Ok(await productService.GetAllBrandsAsync(ct));

        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<TypeDto>>> GetAllTypes(CancellationToken ct)
            => Ok(await productService.GetAllTypesAsync(ct));
    }
}
