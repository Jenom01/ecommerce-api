using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Orders;
using E_Commerce.Application.Orders.Specifications;
using E_Commerce.Application.Payments.Dtos;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Orders;
using E_Commerce.Domain.Payments;

namespace E_Commerce.Application.Payments;

/// <summary>
/// Paying for an order and reacting to the provider's result. The order is the single source of truth for the amount:
/// the client sends no price. It talks to the provider only through <see cref="IPaymentGateway"/>.
/// </summary>
internal sealed class PaymentService(IUnitOfWork unitOfWork, IPaymentGateway gateway,
    PaymentSettings settings) : IPaymentService
{
    public async Task<Result<PaymentIntentDto>> CreateOrReuseIntentAsync(Guid userId, Guid orderId, CancellationToken ct = default)
    {
        // Tracked entity, owner-scoped: someone else's order id finds nothing (404).
        var order = await unitOfWork.GetRepository<Order, Guid>().GetEntityAsync(
            new OrderForUpdateSpecification(userId, orderId), ct);

        if (order is null) return OrderErrors.NotFound;
        if (order.Status == OrderStatus.PaymentReceived) return PaymentErrors.AlreadyPaid;
        if (order.Status == OrderStatus.Cancelled) return PaymentErrors.OrderCancelled;
        if (order.Status == OrderStatus.Refunded) return PaymentErrors.OrderRefunded;

        try
        {
            GatewayIntent intent;

            if (order.PaymentIntentId is { } existingId)
            {
                // Reuse: a failed attempt leaves the payment open, so the customer can try another card on the same one.
                var existing = await gateway.GetIntentAsync(existingId, ct);

                if (existing is null || existing.Status == GatewayIntentStatus.Cancelled)
                    return PaymentErrors.IntentUnavailable;

                // Paid at the provider but our webhook has not arrived yet.
                if (existing.Status == GatewayIntentStatus.Succeeded)
                    return PaymentErrors.AlreadyPaid;

                intent = existing;
            }
            else
            {
                intent = await gateway.CreateIntentAsync(order.Id, ToMinorUnits(order.Total),
                    settings.Currency, ct);
                order.AttachPaymentIntent(intent.Id);

                try
                {
                    await unitOfWork.SaveChangesAsync(ct);
                }
                catch (ConcurrencyConflictException)
                {
                    // Another request changed the order at the same moment. The provider's idempotency key makes a retry safe.
                    return PaymentErrors.Busy;
                }
            }

            return new PaymentIntentDto(order.Id, intent.ClientSecret, order.Total, settings.Currency);
        }
        catch (PaymentRejectedException ex)
        {
            return PaymentErrors.Rejected(ex.Message);
        }
    }

    public async Task<Result<WebhookOutcome>> HandleWebhookAsync(string rawBody, string? signatureHeader, CancellationToken ct = default)
    {
        PaymentEvent? paymentEvent;

        try
        {
            paymentEvent = gateway.ReadWebhook(rawBody, signatureHeader);
        }
        catch (InvalidWebhookException)
        {
            return PaymentErrors.InvalidWebhook;
        }

        // An event type we do not use. Answer success so the provider stops sending it.
        if (paymentEvent is null) return WebhookOutcome.Ignored;

        var order = await unitOfWork.GetRepository<Order, Guid>().GetEntityAsync(
            new OrderByPaymentIntentSpecification(paymentEvent.PaymentIntentId), ct);

        // Not our order (another system on the same Stripe account). A 404 would make Stripe retry for days.
        if (order is null) return WebhookOutcome.Ignored;

        var wasCancelled = order.Status == OrderStatus.Cancelled;

        // Both methods are idempotent: a repeated or reordered event returns false and changes nothing.
        var changed = paymentEvent.Kind == PaymentEventKind.Succeeded
            ? order.MarkPaymentReceived()
            : order.MarkPaymentFailed();

        if (!changed) return WebhookOutcome.Unchanged;

        // A ConcurrencyConflictException is deliberately not caught: it becomes a 500, and Stripe sends the event again.
        await unitOfWork.SaveChangesAsync(ct);

        return paymentEvent.Kind == PaymentEventKind.Succeeded && wasCancelled
            ? WebhookOutcome.PaidAfterCancellation
            : WebhookOutcome.Applied;
    }

    public async Task<Result<RefundDto>> RefundAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await unitOfWork.GetRepository<Order, Guid>()
            .GetEntityAsync(new OrderForRefundSpecification(orderId), ct);
        if (order is null) return OrderErrors.NotFound;

        // A repeated request is a success: nothing is sent to Stripe again.
        if (order.Status == OrderStatus.Refunded)
            return new RefundDto(order.Id, order.RefundId!, order.Total, settings.Currency, "AlreadyRefunded");

        if (order.Status != OrderStatus.PaymentReceived || order.PaymentIntentId is null)
            return PaymentErrors.NotRefundable;

        GatewayRefund refund;
        try
        {
            refund = await gateway.RefundAsync(order.Id, order.PaymentIntentId, ct);
        }
        catch (PaymentRejectedException ex)
        {
            return PaymentErrors.Rejected(ex.Message);
        }

        if (refund.Status == GatewayRefundStatus.Failed) return PaymentErrors.RefundFailed;

        order.MarkRefunded(refund.Id);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            // Someone changed the order between our read and our save.
            // The refund call is safe to repeat: Stripe replays the same refund for the same key.
            return PaymentErrors.Busy;
        }

        return new RefundDto(order.Id, refund.Id, order.Total, settings.Currency, refund.Status.ToString());
    }

    // 12.34 becomes 1234 cents. Math.Round avoids 12.339999 style surprises; decimal has none, but the rule is explicit.
    private static long ToMinorUnits(decimal amount)
        => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
}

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
