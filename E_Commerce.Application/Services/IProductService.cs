using E_Commerce.Application.DTOs;

namespace E_Commerce.Application.Services
{
    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetAllAsync(CancellationToken ct = default);
        Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<IEnumerable<BrandDto>> GetAllBrandsAsync(CancellationToken ct = default);
        Task<IEnumerable<TypeDto>> GetAllTypesAsync(CancellationToken ct = default);
    }
}
