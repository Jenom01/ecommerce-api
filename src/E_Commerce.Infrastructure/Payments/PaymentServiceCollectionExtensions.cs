using E_Commerce.Domain.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stripe;

namespace E_Commerce.Infrastructure.Payments;

/// <summary>
/// Registers the Stripe settings, the Stripe client and the payment gateway.
/// </summary>
internal static class PaymentServiceCollectionExtensions
{
    public static IServiceCollection AddPayments(this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = StripeSettings.FromConfiguration(configuration);
        services.AddSingleton(settings);

        // One client for the whole app: it reuses its HTTP connections.
        services.AddSingleton(new StripeClient(settings.SecretKey));

        // Scoped like the other ports; it holds no state, so singleton would work too.
        services.AddScoped<IPaymentGateway, StripeGateway>();
        return services;
    }
}