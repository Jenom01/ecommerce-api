namespace E_Commerce.Application.Payments;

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