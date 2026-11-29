using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities
{
    public class ProductType : BaseEntity<Guid>
    {
        public string Name { get; set; } = default!;
    }
}
