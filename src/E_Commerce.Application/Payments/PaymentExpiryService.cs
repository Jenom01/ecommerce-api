using E_Commerce.Application.Orders.Specifications;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Orders;
using E_Commerce.Domain.Payments;

namespace E_Commerce.Application.Payments;

/// <summary>
/// Cancels unpaid orders that waited too long. The provider's payment is cancelled first,
/// so a late payment cannot succeed on a cancelled order.
/// </summary>
internal sealed class PaymentExpiryService(IUnitOfWork unitOfWork, IPaymentGateway gateway,
    PaymentSettings settings, TimeProvider clock) : IPaymentExpiryService
{
    public async Task<IReadOnlyList<Guid>> GetExpiredOrderIdsAsync(int batchSize, CancellationToken ct = default)
        => await unitOfWork.GetRepository<Order, Guid>()
            .GetAllAsync(new ExpiredOrderIdsSpecification(Cutoff(), batchSize), ct);

    public async Task<bool> CancelAsync(Guid orderId, CancellationToken ct = default)
    {
        // Loaded again with the cutoff, because the order may have been paid since the id list was read.
        var order = await unitOfWork.GetRepository<Order, Guid>()
            .GetEntityAsync(new ExpiredOrderSpecification(orderId, Cutoff()), ct);

        if (order is null) return false;

        if (order.PaymentIntentId is { } intentId && !await gateway.CancelIntentAsync(intentId, ct))
            return false;   // paid or being processed: the webhook will finish it

        if (!order.Cancel()) return false;

        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    private DateTimeOffset Cutoff() => clock.GetUtcNow() - settings.PendingOrderTimeout;
}
