namespace OrderManagement.Application.Orders.GetOrder;

public sealed class GetOrderByIdHandler
{
    private readonly IOrderRepository _orderRepository;

    public GetOrderByIdHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderDetailsResponse> HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetOrderByIdAsync(
            id,
            cancellationToken);

        if (order is null)
        {
            throw new OrderNotFoundException(id);
        }

        var items = order.Items
            .Select(item => new OrderItemResponse(
                item.Id,
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal))
            .ToList();

        return new OrderDetailsResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAtUtc,
            order.Total,
            items);
    }
}