using E_Commerce.Domain.Identity;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Identity.Dtos;

// The attributes describe the shape of the input (required, format, length). The endpoint filter
// checks them before the service runs. Rules that need the account store, such as
// password strength or a taken email, are checked by Identity and mapped to errors by AuthService.
// [property: ...] is needed on records: without it the attribute lands on the constructor
// parameter and the validator never sees it.

/// <summary>What a client sends to create an account.</summary>
public sealed record RegisterRequest(
    [property: Required, EmailAddress, StringLength(256)] string Email,
    [property: Required, StringLength(128)] string Password,
    [property: Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    [property: Phone, StringLength(20)] string? PhoneNumber = null);

/// <summary>What a client sends to log in.</summary>
public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(256)] string Email,
    [property: Required, StringLength(128)] string Password);

/// <summary>
/// The reply to a successful register or login: who the user is and the token to send back.
/// </summary>
public sealed record AuthResponse(string Email, string DisplayName, string Token, DateTimeOffset ExpiresAt);

/// <summary>
/// The current user's profile. It carries no token: the client already has one.
/// </summary>
public sealed record UserDto(Guid Id, string Email, string DisplayName, string? PhoneNumber, IReadOnlyList<string> Roles);

/// <summary>
/// What a client sends to create or replace an address. <c>IsDefault: true</c> makes it the default;
/// false never removes a default (make another address the default instead).
/// </summary>
public sealed record AddressRequest(
    [property: Required, StringLength(UserAddress.MaxFieldLength)] string FirstName,
    [property: Required, StringLength(UserAddress.MaxFieldLength)] string LastName,
    [property: Required, StringLength(UserAddress.MaxFieldLength)] string Street,
    [property: Required, StringLength(UserAddress.MaxFieldLength)] string City,
    [property: Required, StringLength(UserAddress.MaxFieldLength)] string Country,
    bool IsDefault = false);

/// <summary>
/// An address as the API returns it. Separate from the request because it has an id and the real default flag.
/// </summary>
public sealed record AddressDto(
    Guid Id, string FirstName, string LastName, string Street, string City, string Country, bool IsDefault);
