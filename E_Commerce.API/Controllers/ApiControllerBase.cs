using E_Commerce.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected ActionResult<T> ToActionResult<T>(Result<T> result) where T : notnull
            => result switch
            {
                Error error => ToProblem(error),
                T value => Ok(value)
            };

        private ObjectResult ToProblem(Error error) => Problem(
            title: error.Code,
            detail: error.Description,
            statusCode: error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            });
    }
}
