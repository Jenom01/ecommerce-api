using E_Commerce.Domain.Payments;
using Stripe;

namespace E_Commerce.Infrastructure.Payments;

/// <summary>
/// The Stripe implementation of <see cref="IPaymentGateway"/>. The only class that knows Stripe's types.
/// Registered as scoped; the <see cref="StripeClient"/> it uses is a singleton that reuses its HTTP connections.
/// </summary>
internal sealed class StripeGateway(StripeClient client, StripeSettings settings)
    : IPaymentGateway
{
    public async Task<GatewayIntent> CreateIntentAsync(Guid orderId, long amountInMinorUnits, string currency, CancellationToken ct = default)
    {
        var options = new PaymentIntentCreateOptions
        {
            Amount = amountInMinorUnits,
            Currency = currency,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
            Metadata = new Dictionary<string, string> { ["orderId"] = orderId.ToString() }
        };

        // Same order, same key: Stripe returns the first payment instead of creating another.
        var requestOptions = new RequestOptions { IdempotencyKey = $"order-{orderId:N}" };

        try
        {
            var intent = await client.V1.PaymentIntents.CreateAsync(options, requestOptions, ct);
            return ToGatewayIntent(intent);
        }
        catch (StripeException ex) when (ex.StripeError?.Type == "invalid_request_error")
        {
            throw new PaymentRejectedException(ex.StripeError.Message ?? ex.Message, ex);
        }
    }

    public async Task<GatewayIntent?> GetIntentAsync(string intentId, CancellationToken ct = default)
    {
        try
        {
            return ToGatewayIntent(await client.V1.PaymentIntents.GetAsync(intentId, cancellationToken: ct));
        }
        catch (StripeException ex) when (ex.StripeError?.Code == "resource_missing")
        {
            return null;
        }
    }

    public async Task<bool> CancelIntentAsync(string intentId, CancellationToken ct = default)
    {
        try
        {
            await client.V1.PaymentIntents.CancelAsync(intentId, cancellationToken: ct);
            return true;
        }
        catch (StripeException ex) when (ex.StripeError?.Code == "payment_intent_unexpected_state")
        {
            // Stripe refuses to cancel a payment that is paid or processing. It may also be cancelled already.
            var current = await GetIntentAsync(intentId, ct);
            return current?.Status == GatewayIntentStatus.Cancelled;
        }
    }

    public PaymentEvent? ReadWebhook(string rawBody, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
            throw new InvalidWebhookException("The Stripe-Signature header is missing.");

        Event stripeEvent;

        try
        {
            // Verifies the signature over the exact raw body and rejects events older than 5 minutes (replay protection).
            stripeEvent = EventUtility.ConstructEvent(rawBody, signatureHeader, settings.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex)
        {
            throw new InvalidWebhookException("The webhook signature is not valid.", ex);
        }

        var kind = stripeEvent.Type switch
        {
            EventTypes.PaymentIntentSucceeded => PaymentEventKind.Succeeded,
            EventTypes.PaymentIntentPaymentFailed => PaymentEventKind.Failed,
            _ => (PaymentEventKind?)null
        };

        if (kind is null || stripeEvent.Data.Object is not PaymentIntent intent)
            return null;

        return new PaymentEvent(stripeEvent.Id, kind.Value, intent.Id);
    }

    public async Task<GatewayRefund> RefundAsync(Guid orderId, string paymentIntentId, CancellationToken ct = default)
    {
        try
        {
            // No Amount means "refund everything that is left".
            var options = new RefundCreateOptions
            {
                PaymentIntent = paymentIntentId,
                Reason = "requested_by_customer"
            };
            var request = new RequestOptions { IdempotencyKey = $"refund-{orderId:N}" };

            var refund = await client.V1.Refunds.CreateAsync(options, request, ct);

            var status = refund.Status switch
            {
                "succeeded" => GatewayRefundStatus.Succeeded,
                "failed" or "canceled" => GatewayRefundStatus.Failed,
                _ => GatewayRefundStatus.Pending
            };
            return new GatewayRefund(refund.Id, status);
        }
        catch (StripeException ex) when (ex.StripeError?.Type == "invalid_request_error")
        {
            // For example charge_already_refunded: the request itself cannot succeed, so do not retry.
            throw new PaymentRejectedException(ex.StripeError.Message ?? ex.Message, ex);
        }
    }

    private static GatewayIntent ToGatewayIntent(PaymentIntent intent) => new(
        intent.Id,
        intent.ClientSecret,
        intent.Status switch
        {
            "succeeded" => GatewayIntentStatus.Succeeded,
            "canceled" => GatewayIntentStatus.Cancelled,
            _ => GatewayIntentStatus.Open
        });
}
