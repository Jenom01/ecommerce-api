using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Common.Pagination;

/// <summary>
/// Paging errors and the paging validation, shared by every paged list.
/// Static and internal: it holds no state and is only used inside this project.
/// </summary>
internal static class PagingErrors
{
    public static readonly Error InvalidPageNumber =
        new("Paging.InvalidPageNumber", "Page number must be 1 or greater.", ErrorType.Validation);

    public static readonly Error PageOutOfRange =
        new("Paging.PageOutOfRange", "The requested page is beyond the last page.", ErrorType.Validation);

    public static Error InvalidPageSize(int maxPageSize) =>
        new("Paging.InvalidPageSize", $"Page size must be between 1 and {maxPageSize}.", ErrorType.Validation);

    /// <summary>Returns the first problem with the paging input, or null when it is valid.</summary>
    public static Error? Validate(int pageNumber, int pageSize, int maxPageSize)
    {
        if (pageNumber < 1) return InvalidPageNumber;
        if (pageSize < 1 || pageSize > maxPageSize) return InvalidPageSize(maxPageSize);

        // Beyond this, (pageNumber - 1) * pageSize would overflow int, and no such page can exist.
        if (pageNumber > int.MaxValue / pageSize) return PageOutOfRange;

        return null;
    }
}
