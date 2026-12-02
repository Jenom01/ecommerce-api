using E_Commerce.Application.Common.Results;
using System.Diagnostics;

namespace E_Commerce.API.Responses
{
    /// <summary>Writes an application <see cref="Result{T}"/> as a unified API response.</summary>
    internal static class ResultExtensions
    {
        /// <summary>Converts a result into an HTTP result.</summary>
        /// <param name="result">The application result.</param>
        /// <param name="message">An optional message for successful replies.</param>
        public static IResult ToApiResult<T>(this Result<T> result, string? message = null)
            where T : notnull
            => new ApiResult<T>(result, message);
    }

    internal sealed class ApiResult<T>(Result<T> result, string? message) : IResult where T : notnull
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var meta = new ApiMeta(Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier);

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

        private static ApiResponse<T> Fail(Error error, ApiMeta meta)
            => new ErrorResponse(new ApiError(error.Code, error.Description), meta, error.Description)
            {
                StatusCode = error.Type switch
                {
                    ErrorType.Validation => StatusCodes.Status400BadRequest,
                    ErrorType.NotFound => StatusCodes.Status404NotFound,
                    ErrorType.Conflict => StatusCodes.Status409Conflict,
                    _ => StatusCodes.Status500InternalServerError
                }
            };

        private static Task Write<TBody>(HttpContext httpContext, int statusCode, TBody body)
        {
            httpContext.Response.StatusCode = statusCode;
            return httpContext.Response.WriteAsJsonAsync(body, httpContext.RequestAborted);
        }
    }
}
