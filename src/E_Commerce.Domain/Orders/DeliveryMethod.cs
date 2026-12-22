using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Orders;

/// <summary>
/// A shipping option the customer can choose at checkout (name, description, estimated time, price).
/// It is reference data that the shop changes rarely. Because it is a <see cref="BaseEntity{TKey}"/>, an old
/// option is soft-deleted instead of removed, so orders that used it stay valid. An order copies the name and the
/// price at purchase time, so changing a price here never changes an order that already exists.
/// </summary>
public class DeliveryMethod : BaseEntity<Guid>
{
    public const int MaxShortNameLength = 50;
    public const int MaxDescriptionLength = 100;
    public const int MaxDeliveryTimeLength = 50;

    /// <summary>A short code such as UPS1. It is unique among active methods.</summary>
    public string ShortName { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    /// <summary>Free text for the customer, such as "1-2 Days".</summary>
    public string DeliveryTime { get; private set; } = default!;
    /// <summary>The cost of this option. Zero is allowed (free delivery).</summary>
    public decimal Price { get; private set; }

    // Needed by EF Core to create instances when reading from the database.
    private DeliveryMethod() { }

    /// <summary>
    /// The only public way to create a delivery method, so validation always runs.
    /// </summary>
    public static DeliveryMethod Create(string shortName, string description,
        string deliveryTime, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shortName);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(deliveryTime);

        shortName = shortName.Trim();
        description = description.Trim();
        deliveryTime = deliveryTime.Trim();

        if (shortName.Length > MaxShortNameLength)
            throw new ArgumentException(
                $"Short name cannot exceed {MaxShortNameLength} characters.",
                nameof(shortName));

        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException(
                $"Description cannot exceed {MaxDescriptionLength} characters.",
                nameof(description));

        if (deliveryTime.Length > MaxDeliveryTimeLength)
            throw new ArgumentException(
                $"Delivery time cannot exceed {MaxDeliveryTimeLength} characters.",
                nameof(deliveryTime));

        ArgumentOutOfRangeException.ThrowIfNegative(price);

        return new DeliveryMethod
        {
            ShortName = shortName,
            Description = description,
            DeliveryTime = deliveryTime,
            Price = price
        };
    }
}