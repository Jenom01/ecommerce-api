using E_Commerce.Application.Products.Dtos;
using E_Commerce.Application.Products.Specifications;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;

namespace E_Commerce.Application.Products;

/// <summary>
/// The database version of <see cref="IProductLookup"/>. It is the "inner" part that
/// <see cref="CachedProductLookup"/> wraps, so it does nothing but read.
/// </summary>
internal sealed class ProductLookup(IUnitOfWork unitOfWork, PictureUrlSettings pictureUrl)
    : IProductLookup
{
    public Task<ProductDto?> FindAsync(Guid id, CancellationToken ct = default)
        => unitOfWork.GetRepository<Product, Guid>()
            .GetAsync(new ProductByIdSpecification(id, pictureUrl.BaseUrl), ct);
}
