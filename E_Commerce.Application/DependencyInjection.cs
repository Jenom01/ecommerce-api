using E_Commerce.Application.Mapping;
using E_Commerce.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddAutoMapper(cfg =>
            {
                cfg.LicenseKey = configuration["AutoMapper:LicenseKey"];
                cfg.AddProfile<MappingProfile>();
            });

            services.AddTransient<PictureUrlResolver>();
            services.AddScoped<IProductService, ProductService>();

            return services;
        }
    }
}
