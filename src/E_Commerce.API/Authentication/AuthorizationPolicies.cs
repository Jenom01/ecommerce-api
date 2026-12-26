namespace E_Commerce.API.Authentication;

/// <summary>
/// Names of the authorization policies, so a route never repeats a magic string.
/// </summary>
internal static class AuthorizationPolicies
{
    /// <summary>Shop staff: the Admin and SuperAdmin roles.</summary>
    public const string AdminOnly = nameof(AdminOnly);
}