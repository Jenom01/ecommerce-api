using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Domain.Orders;

/// <summary>
/// One line of an order: a product, the unit price and the quantity <b>as they were at purchase time</b>.
/// It copies the product's name, picture and price instead of pointing at the product, because the catalog
/// changes (a price goes up, a product is renamed or removed) and an invoice must never change afterwards.
/// It is part of the <see cref="Order"/> aggregate: it is created only through <see cref="Order.Create"/>
/// and is never loaded or saved on its own. It derives from <see cref="BaseEntity{TKey}"/> so it follows the
/// same soft-delete rule as its order.
/// </summary>
public class OrderItem : BaseEntity<Guid>
{
    public const int MaxProductNameLength = Product.MaxNameLength;
    public const int MaxPictureUrlLength = Product.MaxPictureUrlLength;

    /// <summary>
    /// The foreign key to the order. Set by EF Core when the item is added to the order's list.
    /// </summary>
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = default!;
    public string PictureUrl { get; private set; } = default!;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    public decimal LineTotal => UnitPrice * Quantity;

    private OrderItem() { }

    /// <summary>
    /// The only public way to create an order line, so validation always runs.
    /// </summary>
    public static OrderItem Create(Guid productId, string productName, string? pictureUrl,
        decimal unitPrice, int quantity)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException(
                "Product ID is required.",
                nameof(productId));

        ArgumentException.ThrowIfNullOrWhiteSpace(productName);

        productName = productName.Trim();

        if (productName.Length > MaxProductNameLength)
            throw new ArgumentException(
                $"Product name cannot exceed {MaxProductNameLength} characters.",
                nameof(productName));

        pictureUrl = pictureUrl?.Trim() ?? string.Empty;

        if (pictureUrl.Length > MaxPictureUrlLength)
            throw new ArgumentException(
                $"Picture URL cannot exceed {MaxPictureUrlLength} characters.",
                nameof(pictureUrl));

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(unitPrice, 0m);
        ArgumentOutOfRangeException.ThrowIfLessThan(quantity, 1);

        return new OrderItem
        {
            ProductId = productId,
            ProductName = productName,
            PictureUrl = pictureUrl,
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }
}