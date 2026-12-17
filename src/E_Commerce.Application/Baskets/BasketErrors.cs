using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Baskets;

/// <summary>
/// Errors for basket operations. Some are methods because the message contains a value.
/// </summary>
internal static class BasketErrors
{
    public static readonly Error ItemsRequired =
        new("Basket.ItemsRequired", "The items list is required.", ErrorType.Validation);

    public static readonly Error DuplicateProduct =
        new("Basket.DuplicateProduct",
            "Each product can appear once. Send the total quantity instead.", ErrorType.Validation);

    public static readonly Error NotFound =
        new("Basket.NotFound", "Basket not found.", ErrorType.NotFound);

    public static readonly Error GuestBasketRequired =
        new("Basket.GuestBasketRequired", "A guest basket id is required.", ErrorType.Validation);

    public static Error TooManyItems(int max) =>
        new("Basket.TooManyItems", $"A basket can hold at most {max} different products.", ErrorType.Validation);

    public static Error InvalidQuantity(int max) =>
        new("Basket.InvalidQuantity", $"Quantity must be between 1 and {max}.", ErrorType.Validation);

    public static Error ProductNotFound(Guid id) =>
        new("Basket.ProductNotFound", $"Product {id} does not exist.", ErrorType.Validation);
}
