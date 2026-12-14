using E_Commerce.Application.Products.Dtos;
using E_Commerce.Domain.Entities;
using System.Linq.Expressions;

namespace E_Commerce.Application.Products.Projections;

/// <summary>
/// The one place that turns a <c>Product</c> into a <c>ProductDto</c>.
/// It is an expression, not a method, so EF Core translates it into SQL and reads only these columns.
/// </summary>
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
