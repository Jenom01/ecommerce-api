using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities
{
    public class Product : BaseEntity<Guid>
    {
        public string Name { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string PictureUrl { get; set; } = default!;
        public decimal Price { get; set; }

        public Guid BrandId { get; set; }
        public ProductBrand Brand { get; set; } = default!;

        public Guid TypeId { get; set; }
        public ProductType Type { get; set; } = default!;
    }
}
