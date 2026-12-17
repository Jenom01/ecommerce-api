using E_Commerce.API.Authentication;
using E_Commerce.API.Filters;
using E_Commerce.API.Responses;
using E_Commerce.Application.Identity;
using E_Commerce.Application.Identity.Dtos;
using System.Security.Claims;

namespace E_Commerce.API.Endpoints.Auth;

/// <summary>
/// Account routes. Register, login and email-exists are public; the rest need a token.
/// Handlers are static methods: they need no instance state, and everything they use arrives as parameters.
/// </summary>
internal sealed class AuthEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("auth").WithTags("auth").NoStore();

        group.MapPost("register", Register)
            .WithValidation<RegisterRequest>()
            .WithSummary("Creates an account and returns a token.")
            .Produces<SuccessResponse<AuthResponse>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapPost("login", Login)
            .WithValidation<LoginRequest>()
            .WithSummary("Checks the email and password and returns a token.")
            .Produces<SuccessResponse<AuthResponse>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapGet("email-exists", EmailExists)
            .WithSummary("Tells whether an email already has an account.")
            .Produces<SuccessResponse<bool>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        // Everything below needs a valid token. One call on the sub-group protects all of it,
        // so a route added here later is protected by default.
        var secured = group.MapGroup(string.Empty).RequireAuthorization();

        secured.MapGet("me", GetCurrentUser)
            .WithSummary("Retrieves the logged-in user.")
            .Produces<SuccessResponse<UserDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        secured.MapGet("addresses", GetAddresses)
            .WithSummary("Lists the logged-in user's addresses, the default first.")
            .Produces<SuccessResponse<IReadOnlyList<AddressDto>>>()
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        secured.MapPost("addresses", CreateAddress)
            .WithValidation<AddressRequest>()
            .WithSummary("Adds an address. The first one is always the default; at most 10.")
            .Produces<SuccessResponse<AddressDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        secured.MapDelete("addresses/{id:guid}", DeleteAddress)
            .WithSummary("Deletes an address. Deleting the default promotes the newest remaining one.")
            .Produces(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        secured.MapPut("addresses/{id:guid}", UpdateAddress)
            .WithValidation<AddressRequest>()
            .WithSummary("Replaces an address. With isDefault: true it becomes the default.")
            .Produces<SuccessResponse<AddressDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> Register(RegisterRequest request, IAuthService service,
        CancellationToken ct)
            => (await service.RegisterAsync(request, ct)).ToApiResult("Registered successfully.");

    private static async Task<IResult> Login(LoginRequest request, IAuthService service,
        CancellationToken ct)
            => (await service.LoginAsync(request, ct)).ToApiResult("Logged in successfully.");

    private static async Task<IResult> EmailExists(string email, IAuthService service,
        CancellationToken ct)
            => (await service.EmailExistsAsync(email, ct)).ToApiResult("Email checked successfully.");

    private static async Task<IResult> GetCurrentUser(ClaimsPrincipal user, IAuthService service,
        CancellationToken ct)
            => (await service.GetCurrentUserAsync(user.GetUserId(), ct)).ToApiResult("User retrieved successfully.");

    private static async Task<IResult> GetAddresses(ClaimsPrincipal user, IAuthService service,
        CancellationToken ct)
            => (await service.GetAddressesAsync(user.GetUserId(), ct)).ToApiResult("Addresses retrieved successfully.");

    private static async Task<IResult> CreateAddress(AddressRequest request, ClaimsPrincipal user,
        IAuthService service, CancellationToken ct)
            => (await service.CreateAddressAsync(user.GetUserId(), request, ct)).ToApiResult("Address added successfully.");

    private static async Task<IResult> UpdateAddress(Guid id, AddressRequest request, ClaimsPrincipal user,
        IAuthService service, CancellationToken ct)
            => (await service.UpdateAddressAsync(user.GetUserId(), id, request, ct)).ToApiResult("Address saved successfully.");

    private static async Task<IResult> DeleteAddress(Guid id, ClaimsPrincipal user, IAuthService service,
        CancellationToken ct)
            => (await service.DeleteAddressAsync(user.GetUserId(), id, ct)).ToApiResult("Address deleted successfully.");
}
