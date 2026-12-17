using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Identity.Dtos;
using E_Commerce.Domain.Identity;

namespace E_Commerce.Application.Identity;

/// <summary>
/// The account rules. It decides what a result means (a taken email is a 409, a wrong password a 401)
/// and creates the token; it never sees <c>UserManager</c>, only the <see cref="IIdentityService"/> port.
/// </summary>
internal sealed class AuthService(IIdentityService identity, ITokenGenerator tokens,
    TimeProvider time) : IAuthService
{
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password)
            || string.IsNullOrWhiteSpace(request.DisplayName))
            return AuthErrors.MissingFields;

        var newUser = new NewUser(request.Email.Trim(), request.DisplayName.Trim(), request.PhoneNumber?.Trim());
        var outcome = await identity.RegisterAsync(newUser, request.Password, ct);

        // Identity reports a taken email as DuplicateUserName and DuplicateEmail (the user name is the email).
        return outcome switch
        {
            UserAccount user => ToAuthResponse(user),
            RegistrationFailure failed => failed.Failures.Any(f => f.Code is "DuplicateEmail" or "DuplicateUserName")
                ? AuthErrors.EmailTaken
                : AuthErrors.RegistrationFailed(failed.Failures)
        };
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return AuthErrors.InvalidCredentials;

        var user = await identity.FindByEmailAsync(request.Email.Trim(), ct);
        if (user is null) return AuthErrors.InvalidCredentials;

        var check = await identity.CheckPasswordAsync(user.Id, request.Password, ct);

        if (check == PasswordCheck.LockedOut) return AuthErrors.LockedOut;
        if (check != PasswordCheck.Succeeded) return AuthErrors.InvalidCredentials;

        return ToAuthResponse(user);
    }

    public async Task<Result<bool>> EmailExistsAsync(string email, CancellationToken ct = default)
        => await identity.EmailExistsAsync(email.Trim(), ct);

    public async Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await identity.FindByIdAsync(userId, ct);
        if (user is null) return AuthErrors.UserNotFound;

        return new UserDto(user.Id, user.Email, user.DisplayName, user.PhoneNumber, user.Roles);
    }

    public async Task<Result<IReadOnlyList<AddressDto>>> GetAddressesAsync(Guid userId, CancellationToken ct = default)
    {
        var addresses = await identity.GetAddressesAsync(userId, ct);

        // A local of the exact interface type converts cleanly to Result<IReadOnlyList<AddressDto>>.
        IReadOnlyList<AddressDto> dtos = addresses.Select(ToDto).ToList();
        return dtos;
    }

    public async Task<Result<AddressDto>> CreateAddressAsync(Guid userId, AddressRequest request, CancellationToken ct = default)
    {
        // The entity throws on invalid input, so check first and return an error instead.
        if (!IsValid(request)) return AuthErrors.InvalidAddress;

        if (await identity.FindByIdAsync(userId, ct) is null) return AuthErrors.UserNotFound;

        var existing = await identity.GetAddressesAsync(userId, ct);

        var key = UserAddress.BuildKey(request.FirstName, request.LastName, request.Street,
            request.City, request.Country);

        if (existing.Any(a => a.NormalizedKey == key)) return AuthErrors.AddressDuplicate;

        if (existing.Count >= UserAddress.MaxPerUser) return AuthErrors.AddressLimitReached;

        // The first address is always the default, so a user with addresses always has one.
        var isDefault = request.IsDefault || existing.Count == 0;

        var address = UserAddress.Create(userId, request.FirstName, request.LastName,
            request.Street, request.City, request.Country, time.GetUtcNow(), isDefault);

        await identity.AddAddressAsync(address, ct);
        return ToDto(address);
    }

    public async Task<Result<AddressDto>> UpdateAddressAsync(
        Guid userId, Guid addressId, AddressRequest request, CancellationToken ct = default)
    {
        if (!IsValid(request)) return AuthErrors.InvalidAddress;

        // Scoped to the owner: someone else's id is simply "not found" (404), never "forbidden",
        // so the API does not reveal that the id exists.
        var address = await identity.GetAddressAsync(userId, addressId, ct);
        if (address is null) return AuthErrors.AddressNotFound;

        var key = UserAddress.BuildKey(request.FirstName, request.LastName, request.Street,
            request.City, request.Country);

        if (key != address.NormalizedKey && await identity.AddressKeyExistsAsync(userId, key, addressId, ct))
            return AuthErrors.AddressDuplicate;

        address.Update(request.FirstName, request.LastName, request.Street, request.City, request.Country);

        // Sending isDefault:true promotes this address. Sending false never removes the default;
        // to move it, promote another address.
        await identity.UpdateAddressAsync(address, makeDefault: request.IsDefault && !address.IsDefault, ct);
        return ToDto(address);
    }

    public async Task<Result> DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default)
    {
        var addresses = await identity.GetAddressesAsync(userId, ct);

        var target = addresses.FirstOrDefault(a => a.Id == addressId);
        if (target is null) return AuthErrors.AddressNotFound;

        // Deleting the default promotes the newest remaining address, so the user keeps a default.
        Guid? newDefaultId = null;
        if (target.IsDefault)
            newDefaultId = addresses
                .Where(a => a.Id != addressId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => (Guid?)a.Id)
                .FirstOrDefault();

        await identity.DeleteAddressAsync(userId, addressId, newDefaultId, ct);
        return new Success();
    }

    private AuthResponse ToAuthResponse(UserAccount user)
    {
        var token = tokens.Create(user);
        return new AuthResponse(user.Email, user.DisplayName, token.Value, token.ExpiresAt);
    }

    private static AddressDto ToDto(UserAddress a)
        => new(a.Id, a.FirstName, a.LastName, a.Street, a.City, a.Country, a.IsDefault);

    private static bool IsValid(AddressRequest a)
        => new[] { a.FirstName, a.LastName, a.Street, a.City, a.Country }
            .All(v => !string.IsNullOrWhiteSpace(v) && v.Trim().Length <= UserAddress.MaxFieldLength);
}
