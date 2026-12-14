using E_Commerce.Application.Products.Dtos;

namespace E_Commerce.Application.Products;

/// <summary>
/// Finds one product by id. It exists so the basket can read the catalog without depending on
/// <c>IProductService</c> (which returns <c>Result</c> and 404s), and so a cache can wrap the lookup
/// without the basket knowing. Internal: only Application uses it.
/// </summary>
internal interface IProductLookup
{
    Task<ProductDto?> FindAsync(Guid id, CancellationToken ct = default);
}
