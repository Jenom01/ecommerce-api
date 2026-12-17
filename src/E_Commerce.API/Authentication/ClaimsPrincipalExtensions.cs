using E_Commerce.Domain.Identity;
using System.Security.Claims;

namespace E_Commerce.API.Authentication;

/// <summary>Reads the current user's id from the token, in one place.</summary>
internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The user id from the <c>sub</c> claim. If it is missing or not a Guid, <see cref="Guid.Empty"/> is returned,
    /// which no account has, so the use case answers "account not found" instead of the API throwing.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : Guid.Empty;
}
