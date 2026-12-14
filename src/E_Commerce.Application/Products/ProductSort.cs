namespace E_Commerce.Application.Products;

/// <summary>
/// The sort options the service understands. Internal: the API only sees text values,
/// so clients can never send an enum number or a column name.
/// </summary>
internal enum ProductSort
{
    NameAsc,
    NameDesc,
    PriceAsc,
    PriceDesc
}

/// <summary>
/// Maps the client's text to <see cref="ProductSort"/> through a fixed list.
/// <c>Enum.TryParse</c> was not used because it also accepts numbers and any enum name.
/// </summary>
internal static class ProductSortOptions
{
    public const string Allowed = "nameAsc, nameDesc, priceAsc, priceDesc";

    private static readonly Dictionary<string, ProductSort> _options =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["nameAsc"] = ProductSort.NameAsc,
            ["nameDesc"] = ProductSort.NameDesc,
            ["priceAsc"] = ProductSort.PriceAsc,
            ["priceDesc"] = ProductSort.PriceDesc
        };

    /// <summary>
    /// Reads the client's choice. A missing value means the default, <see cref="ProductSort.NameAsc"/>.
    /// Returns false for an unknown value, which becomes a 400.
    /// </summary>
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
