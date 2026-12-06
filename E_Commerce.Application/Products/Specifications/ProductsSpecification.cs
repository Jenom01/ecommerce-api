using E_Commerce.Application.Common.Specifications;
using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Projections;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products.Specifications
{
    internal sealed class ProductsSpecification : BaseSpecification<Product, Guid, ProductDto>
    {
        public ProductsSpecification(
            string pictureBaseUrl, int pageNumber, int pageSize,
            Guid? brandId = null, Guid? typeId = null, string? search = null,
            decimal? minPrice = null, decimal? maxPrice = null)
            : base(ProductProjections.ToDto(pictureBaseUrl))
        {
            if (brandId.HasValue) AddCriteria(p => p.BrandId == brandId.Value);
            if (typeId.HasValue) AddCriteria(p => p.TypeId == typeId.Value);
            if (!string.IsNullOrWhiteSpace(search)) AddCriteria(p => p.Name.Contains(search));
            if (minPrice.HasValue) AddCriteria(p => p.Price >= minPrice.Value);
            if (maxPrice.HasValue) AddCriteria(p => p.Price <= maxPrice.Value);

            AddOrderBy(p => p.Name);
            ApplyPaging(pageNumber, pageSize);
        }
    }

    internal sealed class ProductByIdSpecification : BaseSpecification<Product, Guid, ProductDto>
    {
        public ProductByIdSpecification(Guid id, string pictureBaseUrl)
            : base(ProductProjections.ToDto(pictureBaseUrl), p => p.Id == id) { }
    }

    internal sealed class BrandsSpecification : BaseSpecification<ProductBrand, Guid, BrandDto>
    {
        public BrandsSpecification() : base(b => new BrandDto(b.Id, b.Name))
            => AddOrderBy(b => b.Name);
    }

    internal sealed class TypesSpecification : BaseSpecification<ProductType, Guid, TypeDto>
    {
        public TypesSpecification() : base(t => new TypeDto(t.Id, t.Name))
            => AddOrderBy(t => t.Name);
    }
}
