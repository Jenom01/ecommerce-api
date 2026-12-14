using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Products;

/// <summary>
/// Errors for single-product operations. Kept as shared instances, so every place returns the same code.
/// </summary>
internal static class ProductErrors
{
    public static readonly Error NotFound =
        new("Product.NotFound", "Product not found.", ErrorType.NotFound);

    public static readonly Error InvalidSort =
        new("Product.InvalidSort",
            $"Sort must be one of: {ProductSortOptions.Allowed}.", ErrorType.Validation);
}
