using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities;

/// <summary>
/// A product in the catalog. State is changed only through methods that validate it,
/// so a Product can never hold an invalid price or an empty name.
/// </summary>
public class Product : BaseEntity<Guid>
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 1000;
    public const int MaxPictureUrlLength = 500;

    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public string PictureUrl { get; private set; } = default!;
    public decimal Price { get; private set; }

    public Guid BrandId { get; private set; }
    public ProductBrand Brand { get; private set; } = default!;

    public Guid TypeId { get; private set; }
    public ProductType Type { get; private set; } = default!;

    // Needed by EF Core to create instances when reading from the database.
    private Product() { }

    private Product(string name, string description, string pictureUrl,
        decimal price, Guid brandId, Guid typeId)
    {
        SetDetails(name, description, pictureUrl);
        ChangePrice(price);
        ChangeBrand(brandId);
        ChangeType(typeId);
    }

    /// <summary>
    /// The only public way to create a product, so validation always runs.
    /// </summary>
    public static Product Create(string name, string description, string pictureUrl,
        decimal price, Guid brandId, Guid typeId)
            => new(name, description, pictureUrl, price, brandId, typeId);

    public void UpdateDetails(string name, string description, string pictureUrl)
        => SetDetails(name, description, pictureUrl);

    public void ChangePrice(decimal price)
    {
        if (price <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(price), "Price must be greater than zero.");

        Price = price;
    }

    public void ChangeBrand(Guid brandId)
    {
        if (brandId == Guid.Empty)
            throw new ArgumentException("Brand ID is required.", nameof(brandId));

        BrandId = brandId;
    }

    public void ChangeType(Guid typeId)
    {
        if (typeId == Guid.Empty)
            throw new ArgumentException("Type ID is required.", nameof(typeId));

        TypeId = typeId;
    }

    private void SetDetails(string name, string description, string pictureUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(pictureUrl);

        name = name.Trim();
        description = description.Trim();
        pictureUrl = pictureUrl.Trim();

        if (name.Length > MaxNameLength)
            throw new ArgumentException(
                $"Name cannot exceed {MaxNameLength} characters.",
                nameof(name));

        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException(
                $"Description cannot exceed {MaxDescriptionLength} characters.",
                nameof(description));

        if (pictureUrl.Length > MaxPictureUrlLength)
            throw new ArgumentException(
                $"Picture URL cannot exceed {MaxPictureUrlLength} characters.",
                nameof(pictureUrl));

        Name = name;
        Description = description;
        PictureUrl = pictureUrl;
    }
}
