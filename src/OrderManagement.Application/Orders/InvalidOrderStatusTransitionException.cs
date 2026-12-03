using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

public sealed class InvalidOrderStatusTransitionException : ConflictException
{
    public InvalidOrderStatusTransitionException(
        Guid orderId,
        OrderStatus currentStatus,
        OrderStatus requestedStatus)
        : base(
            $"Order '{orderId}' cannot transition from "
            + $"'{currentStatus}' to '{requestedStatus}'.")
    {
        OrderId = orderId;
        CurrentStatus = currentStatus;
        RequestedStatus = requestedStatus;
    }

    public Guid OrderId { get; }

    public OrderStatus CurrentStatus { get; }

    public OrderStatus RequestedStatus { get; }
}