namespace OrderManagement.Application.Orders.PlaceOrder;

public sealed record PlaceOrderCommand(
    Guid CustomerId,
    IReadOnlyCollection<PlaceOrderItem> Items);

public sealed record PlaceOrderItem(
    Guid ProductId,
    int Quantity);

