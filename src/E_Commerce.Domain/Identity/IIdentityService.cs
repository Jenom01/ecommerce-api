namespace E_Commerce.Domain.Identity;

/// <summary>
/// Everything Application needs from the account store. It is a port: Domain says what it needs,
/// Infrastructure answers with ASP.NET Core Identity. It returns plain values and never throws
/// for expected outcomes (a wrong password, a taken email), so the use case can turn them into errors.
/// Roles are not queried one by one: they arrive inside <see cref="UserAccount.Roles"/> when the
/// account is loaded, go into the token at login, and are checked from the token afterwards.
/// </summary>
public interface IIdentityService
{
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);

    Task<bool> UserExistsAsync(Guid id, CancellationToken ct = default);

    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken ct = default);

    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Creates the account with the Customer role.</summary>
    Task<RegistrationResult> RegisterAsync(NewUser user, string password, CancellationToken ct = default);

    /// <summary>
    /// Checks the password and counts the failure. After too many failures the account is locked for a while.
    /// </summary>
    Task<PasswordCheck> CheckPasswordAsync(Guid userId, string password, CancellationToken ct = default);

    /// <summary>
    /// All of the user's addresses, default first, then newest first. Read-only (not tracked).
    /// </summary>
    Task<IReadOnlyList<UserAddress>> GetAddressesAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// One address of this user, tracked so it can be changed and passed to <see cref="UpdateAddressAsync"/>.
    /// Null if it does not exist or belongs to someone else.
    /// </summary>
    Task<UserAddress?> GetAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default);

    /// <summary>
    /// True if this user already has another address with this normalized key. Used when an address is
    /// edited, so it is not compared with itself.
    /// </summary>
    Task<bool> AddressKeyExistsAsync(Guid userId, string normalizedKey, Guid exceptAddressId,
        CancellationToken ct = default);

    /// <summary>
    /// Saves a new address. If it is the default, the previous default is cleared in the same transaction.
    /// </summary>
    Task AddAddressAsync(UserAddress address, CancellationToken ct = default);

    /// <summary>
    /// Saves the changes made to an address from <see cref="GetAddressAsync(Guid, Guid, CancellationToken)"/>.
    /// With <paramref name="makeDefault"/> it becomes the default and the previous default is cleared.
    /// </summary>
    Task UpdateAddressAsync(UserAddress address, bool makeDefault, CancellationToken ct = default);

    /// <summary>
    /// Deletes an address. If <paramref name="newDefaultId"/> is given, that address becomes the default
    /// in the same transaction, so the user is never left with addresses and no default.
    /// </summary>
    Task DeleteAddressAsync(Guid userId, Guid addressId, Guid? newDefaultId, CancellationToken ct = default);
}

/// <summary>
/// Why a registration failed. A wrapper, because a union case must be its own type.
/// </summary>
public sealed record RegistrationFailure(IReadOnlyList<IdentityFailure> Failures);

/// <summary>
/// Either the new <see cref="UserAccount"/> or a <see cref="RegistrationFailure"/>.
/// </summary>
public union RegistrationResult(UserAccount, RegistrationFailure);

/// <summary>
/// One reason a registration failed, such as <c>DuplicateEmail</c> or <c>PasswordTooShort</c>.
/// </summary>
public sealed record IdentityFailure(string Code, string Description);

/// <summary>The outcome of a password check.</summary>
public enum PasswordCheck { Succeeded, InvalidCredentials, LockedOut }