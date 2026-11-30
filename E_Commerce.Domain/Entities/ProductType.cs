using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities
{
    public class ProductType : BaseEntity<Guid>
    {
        public const int MaxNameLength = 100;

        public string Name { get; private set; } = default!;

        private readonly List<Product> _products = [];

        public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

        private ProductType() { }

        private ProductType(string name) => Rename(name);

        public static ProductType Create(string name) => new(name);

        public void Rename(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            name = name.Trim();

            if (name.Length > MaxNameLength)
                throw new ArgumentException($"Name cannot exceed {MaxNameLength} characters.", nameof(name));

            Name = name;
        }
    }
}
