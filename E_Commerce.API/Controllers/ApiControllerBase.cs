using E_Commerce.API.Models;
using E_Commerce.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace E_Commerce.API.Controllers
{
    /// <summary>
    /// Provides common functionality and routing for API controllers.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>
        /// Converts an application result into a unified API response.
        /// </summary>
        /// <typeparam name="T">The successful response type.</typeparam>
        /// <param name="result">The application result.</param>
        /// /// <param name="successMessage">
        /// An optional message describing the successful operation.
        /// </param>
        /// <returns>A unified HTTP response.</returns>
        protected ActionResult<ApiResponse<T>> ToActionResult<T>(Result<T> result,
            string? successMessage = null) where T : notnull
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;

            return result switch
            {
                Error error => ToErrorResponse<T>(error, traceId),
                T value => Ok(ApiResponse<T>.Ok(value, traceId, successMessage))
            };
        }

        private ActionResult<ApiResponse<T>> ToErrorResponse<T>(Error error, string traceId)
            where T : notnull
        {
            var statusCode = error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };

            var response = ApiResponse<T>.Fail(error.Code, error.Description, traceId);
            return StatusCode(statusCode, response);
        }
    }
}
