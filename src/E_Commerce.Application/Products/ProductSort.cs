namespace E_Commerce.Application.Products;

internal enum ProductSort
{
    NameAsc,
    NameDesc,
    PriceAsc,
    PriceDesc
}

internal static class ProductSortOptions
{
    public const string Allowed = "nameAsc, nameDesc, priceAsc, priceDesc";

    /// <summary>
    /// Reads the client's choice. A missing value means the default, <see cref="ProductSort.NameAsc"/>.
    /// </summary>
    private static readonly Dictionary<string, ProductSort> _options =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["nameAsc"] = ProductSort.NameAsc,
            ["nameDesc"] = ProductSort.NameDesc,
            ["priceAsc"] = ProductSort.PriceAsc,
            ["priceDesc"] = ProductSort.PriceDesc
        };

    public static bool TryParse(string? value, out ProductSort sort)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            sort = ProductSort.NameAsc;
            return true;
        }

        return _options.TryGetValue(value.Trim(), out sort);
    }
}
