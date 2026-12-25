using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Payments;
using E_Commerce.Infrastructure.Caching;
using E_Commerce.Infrastructure.Data;
using E_Commerce.Infrastructure.Data.Interceptors;
using E_Commerce.Infrastructure.Data.Seed;
using E_Commerce.Infrastructure.Identity;
using E_Commerce.Infrastructure.Payments;
using E_Commerce.Infrastructure.Redis;
using E_Commerce.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stripe;

namespace E_Commerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<StoreDbContext>((serviceProvider, options) =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"))
                   .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>()));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDataSeeder, DataSeeder>();

        services.AddRedis(configuration);
        services.AddCaching();

        services.AddIdentityModule(configuration);

        var stripeSettings = StripeSettings.FromConfiguration(configuration);
        services.AddSingleton(stripeSettings);
        services.AddSingleton(new StripeClient(stripeSettings.SecretKey));
        services.AddScoped<IPaymentGateway, StripeGateway>();

        return services;
    }
}
