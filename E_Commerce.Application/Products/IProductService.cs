using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;

namespace E_Commerce.Application.Products
{
    public interface IProductService
    {
        Task<Result<IEnumerable<ProductDto>>> GetAllAsync(CancellationToken ct = default);
        Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<Result<IReadOnlyList<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default);
        Task<Result<IReadOnlyList<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default);
    }
}
