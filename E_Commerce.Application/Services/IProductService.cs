using E_Commerce.Application.Common;
using E_Commerce.Application.DTOs;

namespace E_Commerce.Application.Services
{
    public interface IProductService
    {
        Task<Result<IEnumerable<ProductDto>>> GetAllAsync(CancellationToken ct = default);
        Task<Result<ProductDto>> GetByIdAsync(int id, CancellationToken ct = default);
        Task<Result<IEnumerable<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default);
        Task<Result<IEnumerable<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default);
    }
}
