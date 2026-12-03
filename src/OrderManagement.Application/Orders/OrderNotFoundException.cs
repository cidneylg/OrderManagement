using OrderManagement.Application.Common.Exceptions;

namespace OrderManagement.Application.Orders;

public sealed class OrderNotFoundException : NotFoundException
{
    public OrderNotFoundException(Guid orderId)
        : base($"Order with ID '{orderId}' not found.")
    {
        OrderId = orderId;
    }

    public Guid OrderId { get; }
}