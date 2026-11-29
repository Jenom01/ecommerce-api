using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Specifications
{
    public class ProductWithBrandAndTypeSpecification : BaseSpecification<Product, int>
    {
        public ProductWithBrandAndTypeSpecification() => AddIncludes();

        public ProductWithBrandAndTypeSpecification(int id) : base(p => p.Id == id)
            => AddIncludes();

        private void AddIncludes()
        {
            AddInclude(p => p.Brand);
            AddInclude(p => p.Type);
        }
    }
}
