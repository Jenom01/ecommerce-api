namespace E_Commerce.Domain.Common;

/// <summary>
/// One page of items plus the numbers needed to build paging links.
/// <c>TotalCount</c> is the size of the whole filtered list, not of this page.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize,
    int TotalCount)
{
    /// <summary>
    /// Converts the items (for example entity to DTO) and keeps the paging numbers.
    /// </summary>
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> selector)
        => new([.. Items.Select(selector)], PageNumber, PageSize, TotalCount);
}
