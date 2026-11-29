using E_Commerce.Application.Common;

namespace E_Commerce.Application.Errors
{
    internal class ProductErrors
    {
        public static readonly Error NotFound =
            new("Product.NotFound", $"Product not found.", ErrorType.NotFound);
    }
}
