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

    Task<Result<RefundDto>> RefundAsync(Guid orderId, CancellationToken ct = default);
}

/// <summary>Cancels unpaid orders that are too old. Used only by the background job.</summary>
public interface IPaymentExpiryService
{
    /// <summary>
    /// Ids of unpaid orders older than the timeout, oldest first, at most <paramref name="batchSize"/>.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetExpiredOrderIdsAsync(int batchSize, CancellationToken ct = default);

    /// <summary>
    /// Cancels the payment at the provider, then the order. One order per call, so one failure cannot affect the others.
    /// </summary>
    /// <returns>True if the order was cancelled.</returns>
    Task<bool> CancelAsync(Guid orderId, CancellationToken ct = default);
}