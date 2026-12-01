using E_Commerce.API.Models;
using Microsoft.AspNetCore.Diagnostics;
using System.Diagnostics;

namespace E_Commerce.API.ExceptionHandling
{
    /// <summary>
    /// Handles unhandled exceptions and returns standardized API error responses.
    /// </summary>
    public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        : IExceptionHandler
    {
        /// <summary>
        /// Handles an unhandled exception, logs it, and writes an HTTP 500 response.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="exception">The exception that occurred.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>
        /// A value indicating whether the exception was handled.
        /// </returns>
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

            var response = ApiResponse<object>.Fail(
                code: "Server.InternalError",
                description: "An unexpected error occurred.",
                traceId: traceId,
                message: "An unexpected error occurred. Please try again later.");

            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

            await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
            return true;
        }
    }
}
