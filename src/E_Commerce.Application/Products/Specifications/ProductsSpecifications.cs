using E_Commerce.Application.Common.Specifications;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Projections;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products.Specifications;

/// <summary>
/// The product list query: optional filters (AND), one sort option and paging.
/// A filter is only added when its value is given, so an unused filter costs nothing in SQL.
/// </summary>
internal sealed class ProductListSpecification : BaseSpecification<Product, Guid, ProductDto>
{
    public ProductListSpecification(
        string pictureBaseUrl, int pageNumber, int pageSize,
        Guid? brandId = null, Guid? typeId = null, string? search = null,
        decimal? minPrice = null, decimal? maxPrice = null,
        ProductSort sort = ProductSort.NameAsc)
        : base(ProductProjections.ToDto(pictureBaseUrl))
    {
        if (brandId.HasValue) AddCriteria(p => p.BrandId == brandId.Value);
        if (typeId.HasValue) AddCriteria(p => p.TypeId == typeId.Value);
        if (!string.IsNullOrWhiteSpace(search)) AddCriteria(p => p.Name.Contains(search));
        if (minPrice.HasValue) AddCriteria(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) AddCriteria(p => p.Price <= maxPrice.Value);

        ApplySort(sort);
        ApplyPaging(pageNumber, pageSize);
    }

    // Price sorts add the name as a second key, so equal prices keep a fixed order. The evaluator adds Id last.
    private void ApplySort(ProductSort sort)
    {
        switch (sort)
        {
            case ProductSort.NameDesc:
                AddOrderByDescending(p => p.Name);
                break;

            case ProductSort.PriceAsc:
                AddOrderBy(p => p.Price);
                AddThenBy(p => p.Name);
                break;

            case ProductSort.PriceDesc:
                AddOrderByDescending(p => p.Price);
                AddThenBy(p => p.Name);
                break;

            default:
                AddOrderBy(p => p.Name);
                break;
        }
    }
}

/// <summary>
/// One product by id, projected to a DTO.
/// </summary>
internal sealed class ProductByIdSpecification : BaseSpecification<Product, Guid, ProductDto>
{
    public ProductByIdSpecification(Guid id, string pictureBaseUrl)
        : base(ProductProjections.ToDto(pictureBaseUrl), p => p.Id == id) { }
}

/// <summary>
/// All brands, ordered by name.
/// </summary>
internal sealed class BrandsSpecification : BaseSpecification<ProductBrand, Guid, ProductBrandDto>
{
    public BrandsSpecification() : base(b => new ProductBrandDto(b.Id, b.Name))
        => AddOrderBy(b => b.Name);
}

/// <summary>
/// All types, ordered by name.
/// </summary>
internal sealed class TypesSpecification : BaseSpecification<ProductType, Guid, ProductTypeDto>
{
    public TypesSpecification() : base(t => new ProductTypeDto(t.Id, t.Name))
        => AddOrderBy(t => t.Name);
}

/// <summary>
/// Several products by id in one query, read straight from the database. Checkout uses it to compare the
/// basket with the real prices: one query instead of one per item, and never the cached copy that a basket reads.
/// Soft-deleted products are hidden by the global query filter, so they are simply missing from the result.
/// </summary>
internal sealed class ProductsByIdsSpecification : BaseSpecification<Product, Guid, ProductDto>
{
    public ProductsByIdsSpecification(IEnumerable<Guid> ids, string pictureBaseUrl)
        : base(ProductProjections.ToDto(pictureBaseUrl))
    {
        // An array, because EF Core translates array.Contains(x) into SQL IN (...) list.
        var idList = ids.ToArray();
        AddCriteria(p => idList.Contains(p.Id));
    }
}
