using E_Commerce.Application.Products.Dtos;
using E_Commerce.Domain.Entities;
using System.Linq.Expressions;

namespace E_Commerce.Application.Products.Projections
{
    internal static class ProductProjections
    {
        public static Expression<Func<Product, ProductDto>> ToDto(string pictureBasseUrl)
        {
            var prefix = pictureBasseUrl.TrimEnd('/') + "/";

            return p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                PictureUrl = string.IsNullOrEmpty(p.PictureUrl) ? string.Empty : prefix + p.PictureUrl,
                Price = p.Price,
                ProductBrand = p.Brand.Name,
                ProductType = p.Type.Name
            };
        }
    }
}
