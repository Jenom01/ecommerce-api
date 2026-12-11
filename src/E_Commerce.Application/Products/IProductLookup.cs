using E_Commerce.Application.Products.Dtos;

namespace E_Commerce.Application.Products;

internal interface IProductLookup
{
    Task<ProductDto?> FindAsync(Guid id, CancellationToken ct = default);
}
