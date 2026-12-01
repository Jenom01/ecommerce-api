using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using MapsterMapper;

namespace E_Commerce.Application.Products
{
    internal class ProductService(IUnitOfWork unitOfWork, IMapper mapper) : IProductService
    {
        public async Task<Result<IEnumerable<ProductDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var products = await unitOfWork.GetRepository<Product, Guid>()
                .GetAllAsync(new ProductWithBrandAndTypeSpecification(), ct);

            return mapper.Map<IEnumerable<ProductDto>>(products);
        }

        public async Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var product = await unitOfWork.GetRepository<Product, Guid>()
                .GetAsync(new ProductWithBrandAndTypeSpecification(id), ct);

            if (product is null)
                return ProductErrors.NotFound;

            return mapper.Map<ProductDto>(product);
        }

        public async Task<Result<IEnumerable<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default)
        {
            var brands = await unitOfWork.GetRepository<ProductBrand, Guid>().GetAllAsync(ct);

            return mapper.Map<IEnumerable<BrandDto>>(brands);
        }

        public async Task<Result<IEnumerable<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default)
        {
            var types = await unitOfWork.GetRepository<ProductType, Guid>().GetAllAsync(ct);

            return mapper.Map<IEnumerable<TypeDto>>(types);
        }
    }
}
