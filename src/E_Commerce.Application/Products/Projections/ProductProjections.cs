using E_Commerce.Application.Products.Dtos;
using E_Commerce.Domain.Entities;
using System.Linq.Expressions;

namespace E_Commerce.Application.Products.Projections;

internal static class ProductProjections
{
    public static Expression<Func<Product, ProductDto>> ToDto(string pictureBaseUrl)
    {
        var prefix = pictureBaseUrl.TrimEnd('/') + "/";

        return p => new ProductDto(
            p.Id, p.Name, p.Description,
            string.IsNullOrEmpty(p.PictureUrl) ? string.Empty : prefix + p.PictureUrl,
            p.Price, p.Brand.Name, p.Type.Name);
    }
}
