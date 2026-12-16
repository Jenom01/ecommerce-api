using Microsoft.AspNetCore.Identity;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>
/// The application's user account: ASP.NET Core Identity's user plus a display name.
/// It lives in Infrastructure because it inherits from <c>IdentityUser</c>, which Domain and
/// Application must not reference. They see <c>UserAccount</c> instead.
/// The key is a <see cref="Guid"/>, like every other id in this solution.
/// </summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public const int MaxDisplayNameLength = 100;

    /// <summary>
    /// The name shown to the customer. <c>UserName</c> is the email and is not shown.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
}
