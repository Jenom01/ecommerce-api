using E_Commerce.Application.Products;
using E_Commerce.Application.Products.Mapping;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services,
            IConfiguration configuration)
        {
            var baseUrl = configuration["Cloudinary:BaseUrl"]
                ?? throw new InvalidOperationException("BaseUrl is not configured.");

            var mappingConfig = new TypeAdapterConfig();
            new ProductMappingConfig(baseUrl).Register(mappingConfig);
            mappingConfig.Compile();

            services.AddSingleton<IMapper>(new Mapper(mappingConfig));
            services.AddScoped<IProductService, ProductService>();

            return services;
        }
    }
}
