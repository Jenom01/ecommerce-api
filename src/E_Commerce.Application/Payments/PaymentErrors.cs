using E_Commerce.Application.Common.Results;

namespace E_Commerce.Application.Payments;

/// <summary>
/// Errors of the payment use cases. A wrong state of the order is a Conflict (409): the request is fine, the order cannot take it now.
/// </summary>
internal static class PaymentErrors
{
    public static readonly Error AlreadyPaid =
        new("Payment.AlreadyPaid", "This order is already paid, or its payment is being confirmed.", ErrorType.Conflict);

    public static readonly Error OrderCancelled =
        new("Payment.OrderCancelled", "This order was cancelled. Place a new order.", ErrorType.Conflict);

    public static readonly Error OrderRefunded =
        new("Payment.OrderRefunded", "This order was refunded. Place a new order.", ErrorType.Conflict);

    public static readonly Error IntentUnavailable =
        new("Payment.IntentUnavailable", "The payment of this order is no longer available. Contact support.", ErrorType.Conflict);

    public static readonly Error Busy =
        new("Payment.Busy", "The payment is being prepared by another request. Try again.", ErrorType.Conflict);

    public static readonly Error InvalidWebhook =
        new("Payment.InvalidWebhook", "The webhook signature is not valid.", ErrorType.Validation);

    public static readonly Error NotRefundable =
        new("Payment.NotRefundable", "Only a paid order can be refunded.", ErrorType.Conflict);

    public static readonly Error RefundFailed =
        new("Payment.RefundFailed", "The payment provider could not complete the refund. Try again later.", ErrorType.Failure);

    public static Error Rejected(string reason) =>
        new("Payment.Rejected", $"The payment provider refused the payment: {reason}", ErrorType.Validation);
}