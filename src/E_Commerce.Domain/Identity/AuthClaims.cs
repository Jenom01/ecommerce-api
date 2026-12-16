namespace E_Commerce.Domain.Identity;

/// <summary>
/// The claim names used in the token. One list shared by the code that writes the token and the code
/// that reads it, so the two cannot drift apart. The values are the standard short JWT names.
/// </summary>
public static class AuthClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
}