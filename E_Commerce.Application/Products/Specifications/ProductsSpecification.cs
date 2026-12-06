using E_Commerce.Application.Common.Specifications;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products.Specifications
{
    internal sealed class ProductsSpecification : BaseSpecification<Product, Guid>
    {
        public ProductsSpecification(Guid? branId = null, Guid? typeId = null, string? search = null,
            decimal? minPrice = null, decimal? maxPrice = null)
        {
            AddIncludes();

            if (branId.HasValue) AddCriteria(p => p.BrandId == branId.Value);
            if (typeId.HasValue) AddCriteria(p => p.TypeId == typeId.Value);
            if (!string.IsNullOrWhiteSpace(search)) AddCriteria(p => p.Name.Contains(search));
            if (minPrice.HasValue) AddCriteria(p => p.Price >= minPrice);
            if (maxPrice.HasValue) AddCriteria(p => p.Price <= maxPrice);
        }

        public ProductsSpecification(Guid id) : base(p => p.Id == id)
            => AddIncludes();

        private void AddIncludes()
        {
            AddInclude(p => p.Brand);
            AddInclude(p => p.Type);
        }
    }
}
