namespace E_Commerce.Application.Payments.Dtos;

/// <summary>
/// What the browser needs to pay: the secret for Stripe.js, plus the amount and currency to show.
/// The secret is sensitive until the payment ends: it is returned only to the owner of the order, over HTTPS, and is never logged or stored by us.
/// </summary>
public sealed record PaymentIntentDto(Guid OrderId, string ClientSecret, decimal Amount,
    string Currency);

/// <summary>
/// The outcome of a refund. Status is Succeeded, Pending or AlreadyRefunded.
/// </summary>
public sealed record RefundDto(Guid OrderId, string RefundId, decimal Amount, string Currency,
    string Status);