using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities;

/// <summary>
/// A brand, such as a clothing label. Products point to it by <c>BrandId</c>.
/// </summary>
public class ProductBrand : BaseEntity<Guid>
{
    public const int MaxNameLength = 100;

    public string Name { get; private set; } = default!;

    // Private list with a read-only property: outside code cannot add or remove products.
    private readonly List<Product> _products = [];

    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    private ProductBrand() { }

    private ProductBrand(string name) => Rename(name);

    public static ProductBrand Create(string name) => new(name);

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();

        if (name.Length > MaxNameLength)
            throw new ArgumentException($"Name cannot exceed {MaxNameLength} characters.", nameof(name));

        Name = name;
    }
}
