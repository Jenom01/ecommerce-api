namespace E_Commerce.Domain.Common
{
    public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize,
        int TotalCount)
    {
        public PagedResult<TOut> Map<TOut>(Func<T, TOut> selector)
            => new([.. Items.Select(selector)], PageNumber, PageSize, TotalCount);
    }
}
