using E_Commerce.Application.Common.Specifications;
using E_Commerce.Application.Orders.Dtos;
using E_Commerce.Application.Orders.Projections;
using E_Commerce.Domain.Orders;

namespace E_Commerce.Application.Orders.Specifications;

/// <summary>
/// One order of one user. Filtering by the owner as well as the id is what stops a user from reading someone
/// else's order: a foreign id simply finds nothing.
/// </summary>
internal sealed class OrderByIdSpecification : BaseSpecification<Order, Guid, OrderDto>
{
    public OrderByIdSpecification(Guid userId, Guid orderId)
        : base(OrderProjections.ToDto, o => o.Id == orderId && o.UserId == userId) { }
}

/// <summary>
/// The order that a user already created with this idempotency key, if any. Used to answer a repeated
/// checkout with the original order instead of creating a second one.
/// </summary>
internal sealed class OrderByIdempotencyKeySpecification : BaseSpecification<Order, Guid, OrderDto>
{
    public OrderByIdempotencyKeySpecification(Guid userId, Guid idempotencyKey)
        : base(OrderProjections.ToDto, o => o.UserId == userId && o.IdempotencyKey == idempotencyKey) { }
}

/// <summary>One page of a user's orders as summary rows, newest first.</summary>
internal sealed class UserOrdersSpecification : BaseSpecification<Order, Guid, OrderSummaryDto>
{
    public UserOrdersSpecification(Guid userId, int pageNumber, int pageSize)
        : base(OrderProjections.ToSummary, o => o.UserId == userId)
    {
        // The evaluator adds Id as the last sort key, so orders created in the same instant keep a fixed order.
        AddOrderByDescending(o => o.CreatedAt);
        ApplyPaging(pageNumber, pageSize);
    }
}

/// <summary>
/// One delivery method by id. Soft-deleted methods are hidden by the global query filter.
/// </summary>
internal sealed class DeliveryMethodByIdSpecification : BaseSpecification<DeliveryMethod, Guid, DeliveryMethodDto>
{
    public DeliveryMethodByIdSpecification(Guid id)
        : base(d => new DeliveryMethodDto(d.Id, d.ShortName, d.Description, d.DeliveryTime, d.Price), d => d.Id == id) { }
}

/// <summary>All delivery methods, cheapest first.</summary>
internal sealed class DeliveryMethodsSpecification : BaseSpecification<DeliveryMethod, Guid, DeliveryMethodDto>
{
    public DeliveryMethodsSpecification()
        : base(d => new DeliveryMethodDto(d.Id, d.ShortName, d.Description, d.DeliveryTime, d.Price))
            => AddOrderBy(d => d.Price);
}

/// <summary>
/// The order a payment provider's id belongs to, as a tracked entity. The payment webhook uses it:
/// the provider only knows its own id, not ours. Not filtered by user, because no user is logged in
/// during a webhook; the provider's signature is what proves the call is genuine.
/// </summary>
internal sealed class OrderByPaymentIntentSpecification : BaseSpecification<Order, Guid>
{
    public OrderByPaymentIntentSpecification(string paymentIntentId)
        : base(o => o.PaymentIntentId == paymentIntentId) { }
}

/// <summary>
/// One order of one user, as a tracked entity, for changing it (for example attaching a payment intent).
/// Filtering by the owner as well as the id means a user can never change another user's order.
/// </summary>
internal sealed class OrderForUpdateSpecification : BaseSpecification<Order, Guid>
{
    public OrderForUpdateSpecification(Guid userId, Guid orderId)
        : base(o => o.Id == orderId && o.UserId == userId) { }
}

/// <summary>
/// One order by id, tracked, for any user. Only admin-only code may use it.
/// </summary>
internal sealed class OrderForRefundSpecification : BaseSpecification<Order, Guid>
{
    public OrderForRefundSpecification(Guid orderId)
        : base(o => o.Id == orderId) { }
}

/// <summary>
/// The ids of unpaid orders created before the cutoff, oldest first, one batch at a time.
/// </summary>
internal sealed class ExpiredOrderIdsSpecification : BaseSpecification<Order, Guid, Guid>
{
    public ExpiredOrderIdsSpecification(DateTimeOffset cutoff, int batchSize)
        : base(o => o.Id, o => (o.Status == OrderStatus.Pending || o.Status == OrderStatus.PaymentFailed)
                               && o.CreatedAt < cutoff)
    {
        AddOrderBy(o => o.CreatedAt);
        ApplyPaging(1, batchSize);
    }
}

/// <summary>
/// One unpaid order older than the cutoff, as a tracked entity. Null if it was paid or cancelled in the meantime.
/// </summary>
internal sealed class ExpiredOrderSpecification : BaseSpecification<Order, Guid>
{
    public ExpiredOrderSpecification(Guid orderId, DateTimeOffset cutoff)
        : base(o => o.Id == orderId
                    && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.PaymentFailed)
                    && o.CreatedAt < cutoff)
    { }
}