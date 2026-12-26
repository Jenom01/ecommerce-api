using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Payments.Dtos;

namespace E_Commerce.Application.Payments;

/// <summary>
/// The payment use cases. Public so the API can call it; the implementation is internal.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Prepares the payment of one of the user's orders and returns what the browser needs. Safe to call again: it reuses the existing payment.
    /// </summary>
    Task<Result<PaymentIntentDto>> CreateOrReuseIntentAsync(Guid userId, Guid orderId, CancellationToken ct = default);

    /// <summary>Verifies a provider webhook and applies it to the order.</summary>
    Task<Result<WebhookOutcome>> HandleWebhookAsync(string rawBody, string? signatureHeader, CancellationToken ct = default);

    /// <summary>
    /// Refunds a paid order in full. Admin use only: the order is not scoped to a user. Repeating the call returns the same refund.
    /// </summary>
    Task<Result<RefundDto>> RefundAsync(Guid orderId, CancellationToken ct = default);
}
