using E_Commerce.API.Responses;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json;

namespace E_Commerce.API.Filters;

/// <summary>
/// Checks the DataAnnotations on a request body before the handler runs, and answers 400 with one
/// entry per invalid field. This is the field-level part of validation; rules that need data
/// (a taken email, a password policy) stay in the services. It is generic so one class serves every body type.
/// </summary>
internal sealed class ValidationEndpointFilter<TRequest> : IEndpointFilter where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();

        if (request is null)
            return Invalid(context.HttpContext, "The request body is required.", []);

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, new ValidationContext(request), results,
            validateAllProperties: true);

        if (isValid) return await next(context);

        var details = results.SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty),
            (r, member) => new ApiValidationError(JsonNamingPolicy.CamelCase.ConvertName(member),
                r.ErrorMessage ?? "The value is invalid.")).ToList();

        return Invalid(context.HttpContext, "One or more fields are invalid.", details);
    }

    private static IResult Invalid(HttpContext httpContext, string message,
        IReadOnlyList<ApiValidationError> details)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        var error = new ErrorResponse(
            new ApiError("Request.Invalid", message, details), new ApiMeta(traceId), message)
        {
            StatusCode = StatusCodes.Status400BadRequest
        };

        return Results.Json(error, statusCode: error.StatusCode);
    }
}
