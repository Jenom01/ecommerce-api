namespace E_Commerce.Domain.Payments;

/// <summary>
/// The port to the payment provider (Stripe today). The Application layer uses only this interface, so the
/// provider's package stays in Infrastructure and a fake gateway can replace it in tests.
/// Amounts are in the smallest currency unit (cents), which is what providers expect.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>
    /// Creates the payment for an order. Calling it again for the same order returns the same payment
    /// (the provider deduplicates by an idempotency key built from the order id), so a double click is safe.
    /// </summary>
    /// <exception cref="PaymentRejectedException">The provider refused the request, for example the amount is below its minimum.</exception>
    Task<GatewayIntent> CreateIntentAsync(Guid orderId, long amountInMinorUnits, string currency,
        CancellationToken ct = default);

    /// <summary>Reads an existing payment, including the secret the browser needs to complete it. Null if the provider does not know it.</summary>
    Task<GatewayIntent?> GetIntentAsync(string intentId, CancellationToken ct = default);

    /// <summary>
    /// Cancels a payment that is not finished, so it can no longer be paid.
    /// </summary>
    /// <returns>True if the payment is now cancelled (or already was). False if it cannot be cancelled because it is
    /// already paid or being processed; the caller must then leave the order alone and wait for the webhook.</returns>
    Task<bool> CancelIntentAsync(string intentId, CancellationToken ct = default);

    /// <summary>
    /// Checks that a webhook really comes from the provider (signature over the exact raw body) and reads it.
    /// </summary>
    /// <returns>The event, or null for an event type we do not use.</returns>
    /// <exception cref="InvalidWebhookException">The signature is missing, wrong or too old.</exception>
    PaymentEvent? ReadWebhook(string rawBody, string? signatureHeader);

    /// <summary>
    /// Refunds the whole payment. The order id makes the call idempotent at the provider.
    /// </summary>
    Task<GatewayRefund> RefundAsync(Guid orderId, string paymentIntentId, CancellationToken ct = default);
}

/// <summary>A payment as the gateway reports it. <see cref="ClientSecret"/> is private: send it only to the order's owner.</summary>
public sealed record GatewayIntent(string Id, string ClientSecret, GatewayIntentStatus Status);

/// <summary>The only three states we care about. Everything between "created" and "paid" is Open.</summary>
public enum GatewayIntentStatus { Open, Succeeded, Cancelled }

/// <summary>A verified webhook event reduced to what the order needs.</summary>
public sealed record PaymentEvent(string EventId, PaymentEventKind Kind, string PaymentIntentId);

public enum PaymentEventKind { Succeeded, Failed }

/// <summary>What the provider answered: its refund id and where the refund stands.</summary>
public sealed record GatewayRefund(string Id, GatewayRefundStatus Status);

public enum GatewayRefundStatus { Succeeded, Pending, Failed }