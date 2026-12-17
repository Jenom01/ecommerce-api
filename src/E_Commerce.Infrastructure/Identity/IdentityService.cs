using E_Commerce.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>
/// The adapter that answers <see cref="IIdentityService"/> with ASP.NET Core Identity.
/// All use of <c>UserManager</c> is here, so the rest of the solution never depends on it.
/// Scoped, like the context it uses.
/// </summary>
internal sealed class IdentityService(UserManager<AppUser> userManager, AppIdentityDbContext dbContext)
    : IIdentityService
{
    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => await userManager.FindByEmailAsync(email) is not null;

    public Task<bool> UserExistsAsync(Guid id, CancellationToken ct = default)
        => userManager.Users.AnyAsync(u => u.Id == id, ct);

    public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : await ToAccountAsync(user);
    }

    public async Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        return user is null ? null : await ToAccountAsync(user);
    }

    public async Task<RegistrationResult> RegisterAsync(NewUser newUser, string password,
        CancellationToken ct = default)
    {
        var user = new AppUser
        {
            UserName = newUser.Email,   // the email is the login name
            Email = newUser.Email,
            DisplayName = newUser.DisplayName,
            PhoneNumber = newUser.PhoneNumber
        };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded) return new RegistrationFailure(ToFailures(created));

        var inRole = await userManager.AddToRoleAsync(user, Roles.Customer);

        if (!inRole.Succeeded)
        {
            // Do not leave an account without a role behind.
            await userManager.DeleteAsync(user);
            return new RegistrationFailure(ToFailures(inRole));
        }

        return await ToAccountAsync(user);
    }

    public async Task<PasswordCheck> CheckPasswordAsync(Guid userId, string password,
        CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return PasswordCheck.InvalidCredentials;

        if (await userManager.IsLockedOutAsync(user)) return PasswordCheck.LockedOut;

        if (await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.ResetAccessFailedCountAsync(user);
            return PasswordCheck.Succeeded;
        }

        // Counts the failure and locks the account when the limit is reached.
        await userManager.AccessFailedAsync(user);

        return await userManager.IsLockedOutAsync(user)
            ? PasswordCheck.LockedOut
            : PasswordCheck.InvalidCredentials;
    }

    public async Task<IReadOnlyList<UserAddress>> GetAddressesAsync(Guid userId, CancellationToken ct = default)
        => await dbContext.UserAddresses
            .AsNoTracking()                      // a list for reading, nothing to save back
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault) // default first
            .ThenByDescending(a => a.CreatedAt)  // then newest
            .ThenBy(a => a.Id)                   // stable order for equal timestamps
            .ToListAsync(ct);

    // Tracked, so the caller can change it and hand it to UpdateAddressAsync.
    // Filtering by UserId as well as Id is what stops one user reaching another user's address.
    public Task<UserAddress?> GetAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default)
        => dbContext.UserAddresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct);

    public Task<bool> AddressKeyExistsAsync(Guid userId, string normalizedKey, Guid exceptAddressId,
        CancellationToken ct = default)
            => dbContext.UserAddresses.AnyAsync(a => a.UserId == userId &&
                                                     a.NormalizedKey == normalizedKey &&
                                                     a.Id != exceptAddressId, ct);

    // Each write below that touches the default runs in one transaction. The old default is cleared
    // and saved FIRST, then the new one is set: the filtered unique index never sees two
    // defaults at the same moment, and a failure half-way rolls everything back.
    public async Task AddAddressAsync(UserAddress address, CancellationToken ct = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        if (address.IsDefault)
            await ClearDefaultAsync(address.UserId, exceptId: null, ct);

        dbContext.UserAddresses.Add(address);
        await dbContext.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateAddressAsync(UserAddress address, bool makeDefault, CancellationToken ct = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        if (makeDefault)
        {
            await ClearDefaultAsync(address.UserId, exceptId: address.Id, ct);
            address.MakeDefault();
        }

        await dbContext.SaveChangesAsync(ct); // also saves the field changes made by AuthService
        await transaction.CommitAsync(ct);
    }

    public async Task DeleteAddressAsync(Guid userId, Guid addressId, Guid? newDefaultId, CancellationToken ct = default)
    {
        var address = await GetAddressAsync(userId, addressId, ct);
        if (address is null) return; // already gone: deleting twice is not an error

        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        dbContext.UserAddresses.Remove(address);
        await dbContext.SaveChangesAsync(ct);

        // AuthService chose the successor (the newest remaining address); this only applies it.
        if (newDefaultId is { } id && await GetAddressAsync(userId, id, ct) is { } next)
        {
            next.MakeDefault();
            await dbContext.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
    }

    /// <summary>
    /// Clears the user's current default (except <paramref name="exceptId"/>) and saves it.
    /// </summary>
    private async Task ClearDefaultAsync(Guid userId, Guid? exceptId, CancellationToken ct)
    {
        // Loaded as tracked entities, not ExecuteUpdate: the tracker then agrees with the database.
        var defaults = await dbContext.UserAddresses
            .Where(a => a.UserId == userId && a.IsDefault && a.Id != exceptId)
            .ToListAsync(ct);

        if (defaults.Count == 0) return;

        foreach (var previous in defaults) previous.ClearDefault();
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task<UserAccount> ToAccountAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserAccount(user.Id, user.Email!, user.DisplayName, user.PhoneNumber, [.. roles]);
    }

    private static IReadOnlyList<IdentityFailure> ToFailures(IdentityResult result)
        => [.. result.Errors.Select(e => new IdentityFailure(e.Code, e.Description))];
}
