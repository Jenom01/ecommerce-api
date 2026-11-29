using AutoMapper;
using E_Commerce.Application.Common;
using E_Commerce.Application.DTOs;
using E_Commerce.Application.Errors;
using E_Commerce.Application.Specifications;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Services
{
    internal class ProductService(IUnitOfWork unitOfWork, IMapper mapper) : IProductService
    {
        public async Task<Result<IEnumerable<ProductDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var products = await unitOfWork.GetRepository<Product, int>()
                .GetAllAsync(new ProductWithBrandAndTypeSpecification(), ct);

            return mapper.Map<IEnumerable<ProductDto>>(products);
        }

        public async Task<Result<ProductDto>> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var product = await unitOfWork.GetRepository<Product, int>()
                .GetAsync(new ProductWithBrandAndTypeSpecification(id), ct);

            if (product is null)
                return ProductErrors.NotFound;

            return mapper.Map<ProductDto>(product);
        }

        public async Task<Result<IEnumerable<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default)
        {
            var brands = await unitOfWork.GetRepository<ProductBrand, int>().GetAllAsync(ct);

            return mapper.Map<IEnumerable<BrandDto>>(brands);
        }

        public async Task<Result<IEnumerable<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default)
        {
            var types = await unitOfWork.GetRepository<ProductType, int>().GetAllAsync(ct);

            return mapper.Map<IEnumerable<TypeDto>>(types);
        }
    }
}
