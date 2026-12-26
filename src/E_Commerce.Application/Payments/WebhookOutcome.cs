namespace E_Commerce.Application.Payments;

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