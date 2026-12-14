using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Products;

/// <summary>
/// The product use cases the API calls. Public so the API project can depend on it;
/// the implementation stays internal, so callers cannot bypass the interface.
/// </summary>
public interface IProductService
{
    /// <summary>
    /// A page of products, filtered and sorted. The count in the result matches the filters.
    /// </summary>
    Task<Result<PagedResult<ProductDto>>> GetAllAsync(ProductQuery query, CancellationToken ct = default);
    Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<IReadOnlyList<ProductBrandDto>>> GetAllBrandsAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<ProductTypeDto>>> GetAllTypesAsync(CancellationToken ct = default);
}
