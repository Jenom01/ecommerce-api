namespace E_Commerce.Domain.Identity;

/// <summary>
/// A user as the rest of the application sees them: no password hash and no Identity types.
/// This is what lets Application and Domain stay free of ASP.NET Core Identity.
/// </summary>
public sealed record UserAccount(
    Guid Id, string Email, string DisplayName, string? PhoneNumber, IReadOnlyList<string> Roles);

/// <summary>
/// The details needed to create an account. The password is passed separately and never stored in a record.
/// </summary>
public sealed record NewUser(string Email, string DisplayName, string? PhoneNumber);

/// <summary>
/// A signed JWT and the moment it stops being valid.
/// </summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
