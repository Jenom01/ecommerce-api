using System.Text.Json.Serialization;

namespace E_Commerce.API.Models
{
    /// <summary>
    /// Represents the standard API response returned to clients.
    /// </summary>
    /// <typeparam name="T">The type of the response data.</typeparam>
    public sealed class ApiResponse<T>
    {
        /// <summary>
        /// Indicates whether the request completed successfully.
        /// </summary>
        public bool Success { get; private init; }

        /// <summary>
        /// A human-readable message describing the result.
        /// </summary>
        public string? Message { get; private init; }

        /// <summary>
        /// The response data, when the request succeeds.
        /// </summary>
        public T? Data { get; private init; }

        /// <summary>
        /// Error information, when the request fails.
        /// </summary>
        public ApiError? Error { get; private init; }

        /// <summary>
        /// Metadata associated with the response.
        /// </summary>
        public ApiMeta Meta { get; private init; } = new(string.Empty);

        /// <summary>
        /// Creates a successful API response.
        /// </summary>
        /// <param name="data">The response data.</param>
        /// <param name="traceId">The request trace identifier.</param>
        /// <param name="message">An optional success message.</param>
        /// <param name="pagination">Optional pagination metadata.</param>
        /// <returns>A successful API response.</returns>
        public static ApiResponse<T> Ok(T data, string traceId, string? message = null,
            PaginationMeta? pagination = null)
                => new()
                {
                    Success = true,
                    Message = message,
                    Data = data,
                    Meta = new ApiMeta(traceId, pagination)
                };

        /// <summary>
        /// Creates a failed API response.
        /// </summary>
        /// <param name="code">The error code.</param>
        /// <param name="description">A description of the error.</param>
        /// <param name="traceId">The request trace identifier.</param>
        /// <param name="message">An optional message displayed to the client.</param>
        /// <param name="details">Optional validation error details.</param>
        /// <returns>A failed API response.</returns>
        public static ApiResponse<T> Fail(string code, string description, string traceId,
            string? message = null, IReadOnlyList<ApiValidationError>? details = null)
                => new()
                {
                    Success = false,
                    Message = message ?? description,
                    Error = new ApiError(code, description, details),
                    Meta = new ApiMeta(traceId)
                };
    }

    /// <summary>
    /// Represents error information in an API response.
    /// </summary>
    public sealed record ApiError
    {
        /// <summary>
        /// Initializes an API error.
        /// </summary>
        public ApiError(string code, string description,
            IReadOnlyList<ApiValidationError>? details = null)
        {
            Code = code;
            Description = description;
            Details = details;
        }

        /// <summary>
        /// Gets the error code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Gets the error description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets optional validation details.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<ApiValidationError>? Details { get; }
    }

    /// <summary>
    /// Represents an individual validation error.
    /// </summary>
    public sealed record ApiValidationError
    {
        /// <summary>
        /// Initializes a validation error.
        /// </summary>
        public ApiValidationError(string field, string message)
        {
            Field = field;
            Message = message;
        }

        /// <summary>
        /// Gets the name of the invalid field.
        /// </summary>
        public string Field { get; }

        /// <summary>
        /// Gets the validation error message.
        /// </summary>
        public string Message { get; }
    }

    /// <summary>
    /// Contains metadata associated with an API response.
    /// </summary>
    public sealed class ApiMeta
    {
        /// <summary>
        /// Initializes response metadata.
        /// </summary>
        /// <param name="traceId">The request trace identifier.</param>
        /// <param name="pagination">Optional pagination metadata.</param>
        public ApiMeta(string traceId, PaginationMeta? pagination = null)
        {
            TraceId = traceId;
            Pagination = pagination;
        }

        /// <summary>
        /// Gets the request trace identifier.
        /// </summary>
        public string TraceId { get; }

        /// <summary>
        /// Gets optional pagination metadata.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PaginationMeta? Pagination { get; }
    }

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
        public PaginationMeta(int pageNumber, int pageSize, int totalCount)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
            ArgumentOutOfRangeException.ThrowIfNegative(totalCount);

            PageNumber = pageNumber;
            PageSize = pageSize;
            TotalCount = totalCount;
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
