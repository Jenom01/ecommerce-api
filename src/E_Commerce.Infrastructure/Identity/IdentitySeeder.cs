using E_Commerce.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace E_Commerce.Infrastructure.Identity;

internal sealed class IdentitySeeder(UserManager<AppUser> userManager,
    IConfiguration configuration)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var email = configuration["Seed:SuperAdminEmail"];
        var password = configuration["Seed:SuperAdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        if (await userManager.FindByEmailAsync(email) is not null) return;

        var superAdmin = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = "Super Administrator",
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(superAdmin, password);

        if (!created.Succeeded)
            throw new InvalidOperationException(
                "Could not create the seed super admin: " +
                    string.Join(" ", created.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(superAdmin, Roles.SuperAdmin);
    }
}
