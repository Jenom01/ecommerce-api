namespace E_Commerce.API.Responses
{
    /// <summary>
    /// Contains pagination information for a paginated response.
    /// </summary>
    public sealed class PaginationMeta
    {
        /// <summary>
        /// Initializes pagination metadata.
        /// </summary>
        /// <param name="pageNumber">The current page number, starting at one.</param>
        /// <param name="pageSize">The number of items per page.</param>
        /// <param name="totalCount">The total number of available items.</param>
        /// /// <param name="itemCount">The number of items on this page.</param>
        public PaginationMeta(int pageNumber, int pageSize, int totalCount, int itemCount)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
            ArgumentOutOfRangeException.ThrowIfNegative(totalCount);
            ArgumentOutOfRangeException.ThrowIfNegative(itemCount);

            PageNumber = pageNumber;
            PageSize = pageSize;
            TotalCount = totalCount;
            ItemCount = itemCount;
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            HasPreviousPage = pageNumber > 1;
            HasNextPage = pageNumber < TotalPages;
        }

        /// <summary>
        /// Gets the current page number.
        /// </summary>
        public int PageNumber { get; }

        /// <summary>
        /// Gets the number of items per page.
        /// </summary>
        public int PageSize { get; }

        /// <summary>
        /// Gets the number of items on this page. It can be lower than the page size on the last page,
        /// and is zero when there are no results.
        /// </summary>
        public int ItemCount { get; }

        /// <summary>
        /// Gets the total number of available items.
        /// </summary>
        public int TotalCount { get; }

        /// <summary>
        /// Gets the total number of pages.
        /// </summary>
        public int TotalPages { get; }

        /// <summary>
        /// Indicates whether a previous page exists.
        /// </summary>
        public bool HasPreviousPage { get; }

        /// <summary>
        /// Indicates whether a next page exists.
        /// </summary>
        public bool HasNextPage { get; }
    }
}
