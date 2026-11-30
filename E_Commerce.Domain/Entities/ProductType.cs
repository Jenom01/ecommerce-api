using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities
{
    public class ProductType : BaseEntity<Guid>
    {
        public string Name { get; private set; } = default!;

        private readonly List<Product> _products = [];

        public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

        private ProductType() { }

        private ProductType(string name)
        {
            Id = Guid.NewGuid();
            Rename(name);
        }

        public static ProductType Create(string name) => new(name);

        public void Rename(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Name = name.Trim();
        }
    }
}
