using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.GetOrder;

public sealed record OrderDetailsResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    DateTime CreatedAtUtc,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items);

public sealed record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);