using E_Commerce.Application.Baskets;
using E_Commerce.Application.Identity;
using E_Commerce.Application.Orders;
using E_Commerce.Application.Payments;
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

        services.AddSingleton(new BasketSettings(
            TimeSpan.FromDays(ReadPositiveInt(configuration, "Basket:GuestTimeToLiveDays", 7)),
            TimeSpan.FromDays(ReadPositiveInt(configuration, "Basket:UserTimeToLiveDays", 30))));

        services.AddSingleton(ReadPaymentSettings(configuration));

        // The database lookup is registered as itself so the cached version can receive exactly this class.
        // Anyone who asks for IProductLookup gets the cached version.
        services.AddScoped<ProductLookup>();
        services.AddScoped<IProductLookup, CachedProductLookup>();
        services.AddScoped<IBasketService, BasketService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IPaymentExpiryService, PaymentExpiryService>();

        return services;
    }

    private static int ReadPositiveInt(IConfiguration configuration, string key, int fallback)
    {
        var value = int.TryParse(configuration[key], out var parsed) ? parsed : fallback;

        if (value < 1)
            throw new InvalidOperationException($"{key} must be at least 1.");

        return value;
    }

    private static PaymentSettings ReadPaymentSettings(IConfiguration configuration)
    {
        var currency = configuration["Payments:Currency"]?.Trim().ToLowerInvariant();
        if (currency is not { Length: 3 })
            throw new InvalidOperationException("Payments:Currency must be a 3-letter currency code, for example usd.");

        return new PaymentSettings(
            currency,
            TimeSpan.FromMinutes(ReadPositiveInt(configuration, "Payments:PendingOrderTimeoutMinutes", 60)),
            TimeSpan.FromMinutes(ReadPositiveInt(configuration, "Payments:ExpiryCheckIntervalMinutes", 5)));
    }
}
