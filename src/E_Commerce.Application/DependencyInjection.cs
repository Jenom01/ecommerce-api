using E_Commerce.Application.Baskets;
using E_Commerce.Application.Products;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var baseUrl = configuration["Cloudinary:BaseUrl"]
            ?? throw new InvalidOperationException("BaseUrl is not configured.");

        services.AddSingleton(new PictureUrlSettings(baseUrl));
        services.AddScoped<IProductService, ProductService>();

        var days = int.TryParse(configuration["Basket:TimeToLiveDays"], out var parsed)
            ? parsed
            : 7;

        if (days < 1)
            throw new InvalidOperationException("Basket:TimeToLiveDays must be at least 1.");

        services.AddSingleton(new BasketSettings(TimeSpan.FromDays(days)));
        services.AddScoped<ProductLookup>();
        services.AddScoped<IProductLookup, CachedProductLookup>();
        services.AddScoped<IBasketService, BasketService>();

        return services;
    }
}
