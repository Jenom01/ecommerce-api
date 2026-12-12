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
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was cancelled by the client",
                httpContext.Request.Method, httpContext.Request.Path);
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogInformation(badRequest, "Bad request on {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            var invalid = new ErrorResponse(
                new ApiError("Request.Invalid",
                    environment.IsDevelopment() ? badRequest.Message : "The request is invalid."),
                new ApiMeta(traceId), "The request is invalid.")
            {
                StatusCode = badRequest.StatusCode
            };

            httpContext.Response.StatusCode = invalid.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(invalid, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception on {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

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
