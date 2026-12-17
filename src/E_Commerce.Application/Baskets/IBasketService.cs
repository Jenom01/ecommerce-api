using E_Commerce.Application.Baskets.Dtos;
using E_Commerce.Application.Common.Results;
using E_Commerce.Domain.Baskets;

namespace E_Commerce.Application.Baskets;

/// <summary>
/// The basket use cases. The same three operations serve guests and users: the key says whose basket it is.
/// </summary>
public interface IBasketService
{
    Task<Result<BasketDto>> GetAsync(BasketKey key, CancellationToken ct = default);
    Task<Result<BasketDto>> UpdateAsync(BasketKey key, UpdateBasketRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(BasketKey key, CancellationToken ct = default);

    /// <summary>
    /// Moves a guest basket into the user's basket.
    /// </summary>
    Task<Result<MergeBasketResponse>> MergeAsync(Guid userId, Guid guestBasketId, CancellationToken ct = default);
}
