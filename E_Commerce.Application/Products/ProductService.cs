using E_Commerce.Application.Common.Pagination;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using MapsterMapper;

namespace E_Commerce.Application.Products
{
    internal class ProductService(IUnitOfWork unitOfWork, IMapper mapper) : IProductService
    {
        private const int MaxPageSize = 10;

        public async Task<Result<PagedResult<ProductDto>>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
        {
            if (PagingErrors.Validate(pageNumber, pageSize, MaxPageSize) is { } error)
                return error;

            var page = await unitOfWork.GetRepository<Product, Guid>()
                .GetPagedAsync(new ProductsSpecification(pageNumber, pageSize), ct);

            if (page.Items.Count == 0 && pageNumber > 1)
                return PagingErrors.PageOutOfRange;

            return page.Map(mapper.Map<ProductDto>);
        }

        public async Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var product = await unitOfWork.GetRepository<Product, Guid>()
                .GetAsync(new ProductsSpecification(id), ct);

            if (product is null)
                return ProductErrors.NotFound;

            return mapper.Map<ProductDto>(product);
        }

        public async Task<Result<IReadOnlyList<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default)
        {
            var brands = await unitOfWork.GetRepository<ProductBrand, Guid>().GetAllAsync(ct);

            return mapper.Map<IReadOnlyList<BrandDto>>(brands);
        }

        public async Task<Result<IReadOnlyList<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default)
        {
            var types = await unitOfWork.GetRepository<ProductType, Guid>().GetAllAsync(ct);

            return mapper.Map<IReadOnlyList<TypeDto>>(types);
        }
    }
}
