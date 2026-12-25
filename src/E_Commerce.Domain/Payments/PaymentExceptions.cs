namespace E_Commerce.Domain.Payments;

/// <summary>
/// The provider refused a request because of its content (amount too small, invalid currency). The customer or the shop can fix it, so it becomes a 400, not a 500.
/// </summary>
public sealed class PaymentRejectedException(string message, Exception inner) : Exception(message, inner);

/// <summary>
/// A webhook failed signature verification. The request did not come from the provider, or the secret is wrong.
/// </summary>
public sealed class InvalidWebhookException(string message, Exception? inner = null) : Exception(message, inner);