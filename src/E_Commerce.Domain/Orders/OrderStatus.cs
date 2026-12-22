namespace E_Commerce.Domain.Orders;

public enum OrderStatus
{
    /// <summary>The order is placed and waiting for the payment result.</summary>
    Pending,

    /// <summary>The payment provider confirmed the payment. The order can be shipped.</summary>
    PaymentReceived,

    /// <summary>A payment attempt failed. The customer may try again, and a later success is accepted.</summary>
    PaymentFailed
}
