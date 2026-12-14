using E_Commerce.Application.Baskets.Dtos;
using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Baskets;

/// <summary>
/// The basket use cases the API calls.
/// </summary>
public interface IBasketService
{
    Task<Result<BasketDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<Result<BasketDto>> UpdateAsync(Guid id, UpdateBasketRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
}
