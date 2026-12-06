using E_Commerce.Application.Common.Pagination;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products
{
    internal class ProductService(IUnitOfWork unitOfWork, PictureUrlSettings pictureUrl) : IProductService
    {
        private const int MaxPageSize = 10;

        public async Task<Result<PagedResult<ProductDto>>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
        {
            if (PagingErrors.Validate(pageNumber, pageSize, MaxPageSize) is { } error)
                return error;

            var page = await unitOfWork.GetRepository<Product, Guid>()
                .GetPagedAsync(new ProductsSpecification(pictureUrl.BaseUrl, pageNumber, pageSize), ct);

            if (page.Items.Count == 0 && pageNumber > 1)
                return PagingErrors.PageOutOfRange;

            return page;
        }

        public async Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var product = await unitOfWork.GetRepository<Product, Guid>()
                .GetAsync(new ProductByIdSpecification(id, pictureUrl.BaseUrl), ct);

            if (product is null)
                return ProductErrors.NotFound;

            return product;
        }

        public async Task<Result<IReadOnlyList<BrandDto>>> GetAllBrandsAsync(CancellationToken ct = default)
        {
            var brands = await unitOfWork.GetRepository<ProductBrand, Guid>()
                .GetAllAsync(new BrandsSpecification(), ct);

            return brands;
        }

        public async Task<Result<IReadOnlyList<TypeDto>>> GetAllTypesAsync(CancellationToken ct = default)
        {
            var types = await unitOfWork.GetRepository<ProductType, Guid>()
                .GetAllAsync(new TypesSpecification(), ct);

            return types;
        }
    }
}
