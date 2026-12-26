using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Orders;

/// <summary>
/// A customer's purchase: who bought, what, where it goes, how it ships, what it costs and whether it is paid.
/// It is the root of an aggregate (the order plus its <see cref="OrderItem"/> lines), so everything inside is
/// changed only through this class and saved together. Everything the customer agreed to is copied into it at
/// purchase time (address, item names and prices, delivery name and cost), so later changes to the catalog or to
/// the customer's saved addresses never alter an existing order. The order date is <c>CreatedAt</c>.
/// Payment is handled by a separate module; this class only knows the results, through
/// <see cref="MarkPaymentReceived"/>, <see cref="MarkPaymentFailed"/>, <see cref="Cancel"/> and
/// <see cref="MarkRefunded"/>. Each returns false when it changes nothing, so a repeated event is harmless.
/// </summary>
public class Order : BaseEntity<Guid>
{
    public const int MaxGatewayIdLength = 100;

    /// <summary>
    /// The owner's account id. It is a plain id with no database foreign key, because accounts live in the
    /// identity context (another schema and another migration history).
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// The value of the client's <c>Idempotency-Key</c> header. Together with <see cref="UserId"/> it is unique,
    /// so sending the same checkout twice (a double click, a retry after a lost reply) can never create two orders.
    /// </summary>
    public Guid IdempotencyKey { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>
    /// The delivery address copied from the customer's saved address at purchase time.
    /// </summary>
    public OrderAddress ShippingAddress { get; private set; } = default!;

    /// <summary>The chosen delivery method's id, kept for reference.</summary>
    public Guid DeliveryMethodId { get; private set; }

    /// <summary>The delivery method's name at purchase time.</summary>
    public string DeliveryMethodName { get; private set; } = default!;

    /// <summary>The delivery price at purchase time.</summary>
    public decimal DeliveryCost { get; private set; }

    /// <summary>The sum of the lines' totals.</summary>
    public decimal SubTotal { get; private set; }

    /// <summary>What the customer pays: items plus delivery. Calculated, not stored.</summary>
    public decimal Total => SubTotal + DeliveryCost;

    /// <summary>
    /// The payment provider's id for this order's payment (null until the payment module attaches one).
    /// The provider's webhook finds the order by it.
    /// </summary>
    public string? PaymentIntentId { get; private set; }

    /// <summary>
    /// The payment provider's refund id (Stripe: re_...). Null until the order is refunded.
    /// </summary>
    public string? RefundId { get; private set; }

    /// <summary>
    /// Changed by SQL Server on every update. EF Core compares it when saving, so two requests changing
    /// the same order at the same time cannot overwrite each other silently. Never set by my code.
    /// </summary>
    public byte[] RowVersion { get; private set; } = default!;

    // Private list with a read-only property: outside code cannot add or remove lines.
    private readonly List<OrderItem> _items = [];

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // Needed by EF Core to create instances when reading from the database.
    private Order() { }

    /// <summary>
    /// The only public way to create an order, so validation always runs. The order starts as
    /// <see cref="OrderStatus.Pending"/>, and the subtotal is calculated from the lines.
    /// </summary>
    public static Order Create(Guid userId, Guid idempotencyKey, OrderAddress shippingAddress,
        Guid deliveryMethodId, string deliveryMethodName, decimal deliveryCost,
        IEnumerable<OrderItem> items)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        if (idempotencyKey == Guid.Empty)
            throw new ArgumentException(
                "Idempotency key is required.",
                nameof(idempotencyKey));

        ArgumentNullException.ThrowIfNull(shippingAddress);
        ArgumentNullException.ThrowIfNull(items);

        if (deliveryMethodId == Guid.Empty)
            throw new ArgumentException(
                "Delivery method ID is required.",
                nameof(deliveryMethodId));

        ArgumentException.ThrowIfNullOrWhiteSpace(deliveryMethodName);
        ArgumentOutOfRangeException.ThrowIfNegative(deliveryCost);

        var lines = items.ToList();

        if (lines.Count == 0)
            throw new ArgumentException(
                "An order needs at least one item.",
                nameof(items));

        var order = new Order
        {
            UserId = userId,
            IdempotencyKey = idempotencyKey,
            Status = OrderStatus.Pending,
            ShippingAddress = shippingAddress,
            DeliveryMethodId = deliveryMethodId,
            DeliveryMethodName = deliveryMethodName.Trim(),
            DeliveryCost = deliveryCost,
            SubTotal = lines.Sum(line => line.LineTotal)
        };

        order._items.AddRange(lines);
        return order;
    }

    /// <summary>
    /// Records the payment provider's id for this order. It cannot change once the order is paid.
    /// </summary>
    public void AttachPaymentIntent(string paymentIntentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentIntentId);

        if (paymentIntentId.Length > MaxGatewayIdLength)
            throw new ArgumentException(
                $"Payment intent ID cannot exceed {MaxGatewayIdLength} characters.",
                nameof(paymentIntentId));

        if (Status is OrderStatus.PaymentReceived or OrderStatus.Cancelled or OrderStatus.Refunded)
            throw new InvalidOperationException(
                "A paid or cancelled order cannot get a new payment intent.");

        PaymentIntentId = paymentIntentId;
    }

    /// <summary>
    /// The payment succeeded. It works from Pending and from PaymentFailed (a retry that worked).
    /// Providers can send the same event twice, so calling it on a paid order is not an error.
    /// If the order was cancelled in the meantime, the money still arrived, so the status becomes
    /// PaymentReceived. The payment module must log this case, because it normally needs a refund or a shipment decision.
    /// </summary>
    /// <returns>True if the status changed; false if the order was already paid.</returns>
    public bool MarkPaymentReceived()
    {
        if (Status is OrderStatus.PaymentReceived or OrderStatus.Refunded) return false;

        Status = OrderStatus.PaymentReceived;
        return true;
    }

    /// <summary>
    /// A payment attempt failed. Only a pending order can fail: a paid order is never taken back by a late or
    /// repeated failure event.
    /// </summary>
    /// <returns>True if the status changed; false if nothing changed.</returns>
    public bool MarkPaymentFailed()
    {
        if (Status != OrderStatus.Pending) return false;

        Status = OrderStatus.PaymentFailed;
        return true;
    }

    /// <summary>
    /// Records that the full amount was refunded. Only a paid order can be refunded.
    /// Returns false when the order is already refunded, so a repeated call changes nothing.
    /// </summary>
    public bool MarkRefunded(string refundId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refundId);
        if (Status == OrderStatus.Refunded) return false;
        if (Status != OrderStatus.PaymentReceived)
            throw new InvalidOperationException("Only a paid order can be refunded.");

        RefundId = refundId.Trim();
        Status = OrderStatus.Refunded;
        return true;
    }

    /// <summary>
    /// Cancels an order that is not paid. It works from Pending and from PaymentFailed. A paid order cannot be
    /// cancelled here: returning money is a separate, deliberate action. Calling it twice is not an error.
    /// </summary>
    /// <returns>True if the status changed; false if it was already cancelled.</returns>
    /// <exception cref="InvalidOperationException">The order is already paid.</exception>
    public bool Cancel()
    {
        if (Status == OrderStatus.Cancelled) return false;
        if (Status is OrderStatus.PaymentReceived or OrderStatus.Refunded)
            throw new InvalidOperationException("A paid order cannot be cancelled.");

        Status = OrderStatus.Cancelled;
        return true;
    }
}