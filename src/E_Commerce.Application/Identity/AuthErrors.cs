using E_Commerce.Application.Common.Results;
using E_Commerce.Domain.Identity;

namespace E_Commerce.Application.Identity;

/// <summary>
/// Errors for the auth use cases. Shared instances, so every place returns the same code.
/// </summary>
internal static class AuthErrors
{
    // One error for "no such email" and "wrong password": a client must not be able to learn which emails exist.
    public static readonly Error InvalidCredentials =
        new("Auth.InvalidCredentials", "Email or password is incorrect.", ErrorType.Unauthorized);

    public static readonly Error LockedOut =
        new("Auth.LockedOut", "Too many failed attempts. Try again later.", ErrorType.Unauthorized);

    public static readonly Error EmailTaken =
        new("Auth.EmailTaken", "An account with this email already exists.", ErrorType.Conflict);

    public static readonly Error MissingFields =
        new("Auth.MissingFields", "Email, password and display name are required.", ErrorType.Validation);

    // The token is valid but the account behind it is gone.
    public static readonly Error UserNotFound =
        new("Auth.UserNotFound", "The account no longer exists.", ErrorType.Unauthorized);

    public static readonly Error AddressNotFound =
        new("Address.NotFound", "Address not found.", ErrorType.NotFound);

    public static readonly Error AddressDuplicate =
        new("Address.Duplicate", "This address is already saved.", ErrorType.Conflict);

    public static readonly Error AddressLimitReached =
        new("Address.LimitReached",
            $"You can save at most {UserAddress.MaxPerUser} addresses. Delete one first.",
            ErrorType.Validation);

    public static readonly Error InvalidAddress =
        new("Address.Invalid",
            $"Every address field is required and can have at most {UserAddress.MaxFieldLength} characters.",
            ErrorType.Validation);

    public static Error RegistrationFailed(IEnumerable<IdentityFailure> failures) =>
        new("Auth.RegistrationFailed",
            string.Join(" ", failures.Select(f => f.Description)), ErrorType.Validation);
}