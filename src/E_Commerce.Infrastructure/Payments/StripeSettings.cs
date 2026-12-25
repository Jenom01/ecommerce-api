using Microsoft.Extensions.Configuration;

namespace E_Commerce.Infrastructure.Payments;

/// <summary>
/// The Stripe secrets, read once and checked at startup so a missing key stops the app at once instead of failing at the
/// first payment. A class, not a record: a record's generated ToString would print the keys into a log line.
/// </summary>
internal sealed class StripeSettings
{
    public const string SectionName = "Stripe";

    public required string SecretKey { get; init; }
    public required string WebhookSecret { get; init; }

    public static StripeSettings FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var secretKey = section["SecretKey"];
        var webhookSecret = section["WebhookSecret"];

        if (string.IsNullOrWhiteSpace(secretKey) || !secretKey.StartsWith("sk_", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Stripe:SecretKey must be set to a Stripe secret key (sk_...). Use user-secrets or an environment variable.");

        if (string.IsNullOrWhiteSpace(webhookSecret) || !webhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Stripe:WebhookSecret must be set to a Stripe signing secret (whsec_...). Use user-secrets or an environment variable.");

        return new StripeSettings { SecretKey = secretKey, WebhookSecret = webhookSecret };
    }
}