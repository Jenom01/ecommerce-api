using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Products;

/// <summary>
/// Errors and validation for the product list filters. Static: it needs no state.
/// </summary>
internal static class ProductQueryErrors
{
    public const int MaxSearchLength = 100;

    public static readonly Error NegativePrice =
        new("Product.InvalidPrice", "Prices cannot be negative.", ErrorType.Validation);

    public static readonly Error InvalidPriceRange =
        new("Product.InvalidPriceRange", "minPrice cannot be greater than maxPrice.", ErrorType.Validation);

    public static readonly Error SearchTooLong =
        new("Product.SearchTooLong", $"Search text can be at most {MaxSearchLength} characters.", ErrorType.Validation);

    /// <summary>
    /// Returns the first problem with the filters, or null when they are valid.
    /// </summary>
    public static Error? Validate(ProductQuery query)
    {
        if (query.MinPrice < 0 || query.MaxPrice < 0) return NegativePrice;
        if (query.MinPrice > query.MaxPrice) return InvalidPriceRange;
        if (query.Search?.Trim().Length > MaxSearchLength) return SearchTooLong;

        return null;
    }
}
