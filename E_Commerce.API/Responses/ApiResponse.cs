using System.Text.Json.Serialization;

namespace E_Commerce.API.Responses
{
    /// <summary>The body of every API reply: either a success or an error.</summary>
    /// <typeparam name="T">The type of data returned on success.</typeparam>
    internal union ApiResponse<T>(SuccessResponse<T>, ErrorResponse);

    /// <summary>A successful reply.</summary>
    /// <typeparam name="T">The type of data returned.</typeparam>
    /// <param name="Data">The response data.</param>
    /// <param name="Meta">Metadata such as the trace ID.</param>
    /// <param name="Message">An optional message for the client.</param>
    internal sealed record SuccessResponse<T>(T Data, ApiMeta Meta, string? Message = null)
    {
        /// <summary>Always <c>true</c>.</summary>
        [JsonPropertyOrder(-1)]
        public bool Success => true;
    }

    /// <summary>A failed reply.</summary>
    /// <param name="Error">What went wrong.</param>
    /// <param name="Meta">Metadata such as the trace ID.</param>
    /// <param name="Message">An optional message for the client.</param>
    internal sealed record ErrorResponse(ApiError Error, ApiMeta Meta, string? Message = null)
    {
        /// <summary>Always <c>false</c>.</summary>
        [JsonPropertyOrder(-1)]
        public bool Success => false;

        /// <summary>The HTTP status code to send. It is not part of the JSON body.</summary>
        [JsonIgnore]
        public int StatusCode { get; init; } = StatusCodes.Status500InternalServerError;
    }

    /// <summary>Describes an error.</summary>
    /// <param name="Code">A stable, machine-readable code.</param>
    /// <param name="Description">A readable description.</param>
    /// <param name="Details">Optional per-field validation errors.</param>
    internal sealed record ApiError(
        string Code, string Description, IReadOnlyList<ApiValidationError>? Details = null);

    /// <summary>An error for one invalid field.</summary>
    /// <param name="Field">The name of the field.</param>
    /// <param name="Message">The validation message.</param>
    internal sealed record ApiValidationError(string Field, string Message);

    /// <summary>Metadata sent with every reply.</summary>
    /// <param name="TraceId">The request trace identifier.</param>
    /// <param name="Pagination">Pagination details, for paged lists.</param>
    internal sealed record ApiMeta(string TraceId, PaginationMeta? Pagination = null);
}
