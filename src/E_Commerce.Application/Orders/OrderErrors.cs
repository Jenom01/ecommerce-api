using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Orders;

/// <summary>
/// Errors for the order use cases. Shared instances, so every place returns the same code.
/// Some are methods because the message contains a value.
/// </summary>
internal static class OrderErrors
{
    public static readonly Error IdempotencyKeyRequired =
        new("Order.IdempotencyKeyRequired",
            "Send an Idempotency-Key header with a new Guid for every checkout. " +
            "Repeat the same key to retry safely.",
            ErrorType.Validation);

    public static readonly Error DeliveryMethodRequired =
        new("Order.DeliveryMethodRequired", "A delivery method is required.",
            ErrorType.Validation);

    public static readonly Error DeliveryMethodNotFound =
        new("Order.DeliveryMethodNotFound", "The delivery method does not exist.",
            ErrorType.Validation);

    public static readonly Error BasketEmpty =
        new("Order.BasketEmpty", "Your basket is empty.",
            ErrorType.Validation);

    public static readonly Error AddressRequired =
        new("Order.AddressRequired",
            "Save a delivery address and make it the default, or send an addressId.",
            ErrorType.Validation);

    public static readonly Error AddressNotFound =
        new("Order.AddressNotFound", "The address does not exist.",
            ErrorType.Validation);

    public static readonly Error NotFound =
        new("Order.NotFound", "Order not found.",
            ErrorType.NotFound);

    /// <summary>
    /// The basket no longer matches the catalog. A conflict (409): the client should save the basket again
    /// to refresh the prices, show the customer the new total and try again.
    /// </summary>
    public static Error BasketOutdated(IEnumerable<string> productNames) =>
        new("Order.BasketOutdated",
            "These products changed price or are no longer available: " +
            $"{string.Join(", ", productNames)}. Update your basket and try again.",
            ErrorType.Conflict);
}