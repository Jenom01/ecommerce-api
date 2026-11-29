using E_Commerce.Application.Specifications;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products
{
    public class ProductWithBrandAndTypeSpecification : BaseSpecification<Product, Guid>
    {
        public ProductWithBrandAndTypeSpecification() => AddIncludes();

        public ProductWithBrandAndTypeSpecification(Guid id) : base(p => p.Id == id)
            => AddIncludes();

        private void AddIncludes()
        {
            AddInclude(p => p.Brand);
            AddInclude(p => p.Type);
        }
    }
}
