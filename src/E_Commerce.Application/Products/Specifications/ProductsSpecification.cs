using E_Commerce.Application.Common.Specifications;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Projections;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products.Specifications;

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

internal sealed class ProductByIdSpecification : BaseSpecification<Product, Guid, ProductDto>
{
    public ProductByIdSpecification(Guid id, string pictureBaseUrl)
        : base(ProductProjections.ToDto(pictureBaseUrl), p => p.Id == id) { }
}

internal sealed class BrandsSpecification : BaseSpecification<ProductBrand, Guid, ProductBrandDto>
{
    public BrandsSpecification() : base(b => new ProductBrandDto(b.Id, b.Name))
        => AddOrderBy(b => b.Name);
}

internal sealed class TypesSpecification : BaseSpecification<ProductType, Guid, ProductTypeDto>
{
    public TypesSpecification() : base(t => new ProductTypeDto(t.Id, t.Name))
        => AddOrderBy(t => t.Name);
}
