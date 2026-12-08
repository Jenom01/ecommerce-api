using E_Commerce.API.Responses;
using Microsoft.AspNetCore.Diagnostics;
using System.Diagnostics;

namespace E_Commerce.API.ExceptionHandling;

/// <summary>Logs unhandled exceptions and returns a unified 500 response.</summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was cancelled by the client",
                httpContext.Request.Method, httpContext.Request.Path);
            return true;
        }

        logger.LogError(exception, "Unhandled exception on {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        var description = environment.IsDevelopment()
            ? exception.Message
            : "An unexpected error occurred.";

        var response = new ErrorResponse(
            new ApiError("Server.InternalError", description),
            new ApiMeta(traceId), "An unexpected error occurred. Please try again later.");

        httpContext.Response.StatusCode = response.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }
}
