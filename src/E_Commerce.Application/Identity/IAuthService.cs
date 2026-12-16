using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Identity.Dtos;

namespace E_Commerce.Application.Identity;

/// <summary>
/// The account use cases the API calls. Public so the API can depend on it; the implementation is internal.
/// </summary>
public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<Result<bool>> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<AddressDto>>> GetAddressesAsync(Guid userId, CancellationToken ct = default);
    Task<Result<AddressDto>> CreateAddressAsync(Guid userId, AddressRequest request, CancellationToken ct = default);
    Task<Result<AddressDto>> UpdateAddressAsync(Guid userId, Guid addressId, AddressRequest request, CancellationToken ct = default);
    Task<Result> DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default);

}
