using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities
{
    public class ProductBrand : BaseEntity<Guid>
    {
        public string Name { get; private set; } = default!;

        private readonly List<Product> _products = [];

        public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

        private ProductBrand() { }

        private ProductBrand(string name)
        {
            Id = Guid.NewGuid();
            Rename(name);
        }

        public static ProductBrand Create(string name) => new(name);

        public void Rename(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Name = name.Trim();
        }
    }
}
