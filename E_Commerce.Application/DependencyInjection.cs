using E_Commerce.Application.Products;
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

            services.AddSingleton(new PictureUrlSettings(baseUrl));
            services.AddScoped<IProductService, ProductService>();

            return services;
        }
    }
}
