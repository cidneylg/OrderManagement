using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.PlaceOrder;

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    DateTime CreatedAtUtc,
    decimal Total);
