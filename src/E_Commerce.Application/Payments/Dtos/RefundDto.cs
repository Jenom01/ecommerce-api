namespace E_Commerce.Application.Payments.Dtos;

/// <summary>
/// The outcome of a refund. Status is Succeeded, Pending or AlreadyRefunded.
/// </summary>
public sealed record RefundDto(Guid OrderId, string RefundId, decimal Amount, string Currency,
    string Status);