using E_Commerce.Application.Products.Dtos;
using E_Commerce.Domain.Entities;
using Mapster;

namespace E_Commerce.Application.Products.Mapping
{
    internal class ProductMappingConfig(string baseUrl) : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Product, ProductDto>()
                .Map(d => d.ProductBrand, s => s.Brand.Name)
                .Map(d => d.ProductType, s => s.Type.Name)
                .Map(d => d.PictureUrl, s => BuildPictureUrl(baseUrl, s.PictureUrl));
        }

        private static string BuildPictureUrl(string baseUrl, string path)
            => string.IsNullOrEmpty(path)
                ? string.Empty
                : $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }
}
