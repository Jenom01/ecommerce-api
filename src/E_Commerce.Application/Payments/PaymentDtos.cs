namespace E_Commerce.Application.Payments;

/// <summary>
/// What the browser needs to pay: the secret for Stripe.js, plus the amount and currency to show.
/// The secret is sensitive until the payment ends: it is returned only to the owner of the order, over HTTPS, and is never logged or stored by us.
/// </summary>
public sealed record PaymentIntentDto(Guid OrderId, string ClientSecret, decimal Amount, string Currency);

/// <summary>
/// What a webhook did. The endpoint logs it; the provider only needs a 200 either way.
/// </summary>
public enum WebhookOutcome
{
    /// <summary>An event type we do not use, or an order we do not know.</summary>
    Ignored,
    /// <summary>The order status changed.</summary>
    Applied,
    /// <summary>A repeated or out-of-order event; nothing to change.</summary>
    Unchanged,
    /// <summary>
    /// The money arrived for an order that was cancelled in the meantime. Needs a human decision (refund or ship).
    /// </summary>
    PaidAfterCancellation
}