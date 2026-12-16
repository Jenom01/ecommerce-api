using E_Commerce.Application.Common.Results;
using E_Commerce.Domain.Common;
using System.Diagnostics;

namespace E_Commerce.API.Responses;

/// <summary>Writes an application <see cref="Result{T}"/> as a unified API response.</summary>
internal static class ResultExtensions
{
    /// <summary>Converts a result into an HTTP result.</summary>
    /// <param name="result">The application result.</param>
    /// <param name="message">An optional message for successful replies.</param>
    public static IResult ToApiResult<T>(this Result<T> result, string? message = null)
        where T : notnull
        => new ApiResult<T>(result, message);

    /// <summary>
    /// Converts a paged result: the items go in <c>data</c> and the paging details in <c>meta.pagination</c>.
    /// </summary>
    /// <param name="result">The application result holding a page.</param>
    /// <param name="message">An optional message for successful replies.</param>
    public static IResult ToApiResult<T>(this Result<PagedResult<T>> result, string? message = null)
        => result switch
        {
            Error error => new ApiResult<IReadOnlyList<T>>(error, message),
            PagedResult<T> page => new ApiResult<IReadOnlyList<T>>(page.Items, message,
                new PaginationMeta(page.PageNumber, page.PageSize, page.TotalCount, page.Items.Count))
        };

    /// <summary>
    /// Converts a result that carries no data. The reply body has an empty <c>data</c> object.
    /// </summary>
    /// <param name="result">The application result.</param>
    /// <param name="message">An optional message for successful replies.</param>
    public static IResult ToApiResult(this Result result, string? message = null)
        => result switch
        {
            Error error => new ApiResult<Success>(error, message),
            Success success => new ApiResult<Success>(success, message)
        };
}

/// <summary>
/// An <c>IResult</c>: it writes itself to the response, so endpoints just return it.
/// This is where an application <c>Result</c> becomes a status code and the standard JSON body.
/// </summary>
internal sealed class ApiResult<T>(Result<T> result, string? message,
    PaginationMeta? pagination = null) : IResult where T : notnull
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var meta = new ApiMeta(Activity.Current?.TraceId.ToString()
            ?? httpContext.TraceIdentifier, pagination);

        var response = result switch
        {
            Error error => Fail(error, meta),
            T value => Succeed(value, meta, message)
        };

        return response switch
        {
            SuccessResponse<T> success => Write(httpContext, StatusCodes.Status200OK, success),
            ErrorResponse failure => Write(httpContext, failure.StatusCode, failure)
        };
    }

    private static ApiResponse<T> Succeed(T value, ApiMeta meta, string? message)
        => new SuccessResponse<T>(value, meta, message);

    // The only place that maps ErrorType to an HTTP status code.
    private static ApiResponse<T> Fail(Error error, ApiMeta meta)
        => new ErrorResponse(new ApiError(error.Code, error.Description), meta, error.Description)
        {
            StatusCode = error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                _ => StatusCodes.Status500InternalServerError
            }
        };

    private static Task Write<TBody>(HttpContext httpContext, int statusCode, TBody body)
    {
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync(body, httpContext.RequestAborted);
    }
}
