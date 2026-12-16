using E_Commerce.Application.Baskets;
using E_Commerce.Application.Identity;
using E_Commerce.Application.Products;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application;

/// <summary>
/// Registers the Application services. Public, because the API's <c>Program.cs</c> calls it;
/// everything it registers is internal.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var baseUrl = configuration["Cloudinary:BaseUrl"]
            ?? throw new InvalidOperationException("BaseUrl is not configured.");

        // Settings are singletons: they never change while the app runs.
        services.AddSingleton(new PictureUrlSettings(baseUrl));
        services.AddScoped<IProductService, ProductService>();

        var days = int.TryParse(configuration["Basket:TimeToLiveDays"], out var parsed)
            ? parsed
            : 7;

        if (days < 1)
            throw new InvalidOperationException("Basket:TimeToLiveDays must be at least 1.");

        services.AddSingleton(new BasketSettings(TimeSpan.FromDays(days)));
        // The database lookup is registered as itself so the cached version can receive exactly this class.
        // Anyone who asks for IProductLookup gets the cached version.
        services.AddScoped<ProductLookup>();
        services.AddScoped<IProductLookup, CachedProductLookup>();
        services.AddScoped<IBasketService, BasketService>();

        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
