using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Products;

internal static class ProductErrors
{
    public static readonly Error NotFound =
        new("Product.NotFound", "Product not found.", ErrorType.NotFound);

    public static readonly Error InvalidSort =
        new("Product.InvalidSort",
            $"Sort must be one of: {ProductSortOptions.Allowed}.", ErrorType.Validation);
}
