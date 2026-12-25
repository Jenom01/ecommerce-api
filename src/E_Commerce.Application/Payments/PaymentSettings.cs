namespace E_Commerce.Application.Payments;

/// <summary>
/// Payment rules that are not secrets. Read once at startup and checked, like <c>BasketSettings</c>,
/// so a wrong value stops the app immediately instead of failing at the first payment.
/// </summary>
/// <param name="Currency">Lowercase ISO currency code that orders are charged in, for example "usd".</param>
/// <param name="PendingOrderTimeout">How long an unpaid order stays open before the expiry job cancels it.</param>
/// <param name="ExpiryCheckInterval">How often the expiry job looks for unpaid orders that are too old.</param>
public sealed record PaymentSettings(string Currency, TimeSpan PendingOrderTimeout, TimeSpan ExpiryCheckInterval);