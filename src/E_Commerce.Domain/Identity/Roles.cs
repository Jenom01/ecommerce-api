namespace E_Commerce.Domain.Identity;

/// <summary>
/// The role names. Constants, so a typo is a compile error instead of a silent 403.
/// </summary>
public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
