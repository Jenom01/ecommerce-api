using E_Commerce.Application.Common.Pagination;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products;

/// <summary>
/// Product use cases. It validates input, builds a specification and asks the repository to run it.
/// It never touches <c>DbContext</c>, so it stays independent of EF Core and easy to test.
/// </summary>
internal sealed class ProductService(IUnitOfWork unitOfWork, PictureUrlSettings pictureUrl)
    : IProductService
{
    // Upper limit so a client cannot request the whole catalog in one call.
    private const int MaxPageSize = 10;

    public async Task<Result<PagedResult<ProductDto>>> GetAllAsync(ProductQuery query, CancellationToken ct = default)
    {
        if (PagingErrors.Validate(query.PageNumber, query.PageSize, MaxPageSize) is { } pagingError)
            return pagingError;

        if (ProductQueryErrors.Validate(query) is { } queryError)
            return queryError;

        if (!ProductSortOptions.TryParse(query.Sort, out var sort))
            return ProductErrors.InvalidSort;

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var spec = new ProductListSpecification(
            pictureUrl.BaseUrl, query.PageNumber, query.PageSize,
            brandId: query.BrandId, typeId: query.TypeId, search: search,
            minPrice: query.MinPrice, maxPrice: query.MaxPrice, sort: sort);

        var page = await unitOfWork.GetRepository<Product, Guid>().GetPagedAsync(spec, ct);

        // An empty page 1 is a valid empty list; an empty later page means the client went past the end.
        if (page.Items.Count == 0 && query.PageNumber > 1)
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

    public async Task<Result<IReadOnlyList<ProductBrandDto>>> GetAllBrandsAsync(CancellationToken ct = default)
    {
        var brands = await unitOfWork.GetRepository<ProductBrand, Guid>()
            .GetAllAsync(new BrandsSpecification(), ct);

        return brands;
    }

    public async Task<Result<IReadOnlyList<ProductTypeDto>>> GetAllTypesAsync(CancellationToken ct = default)
    {
        var types = await unitOfWork.GetRepository<ProductType, Guid>()
            .GetAllAsync(new TypesSpecification(), ct);

        return types;
    }
}
