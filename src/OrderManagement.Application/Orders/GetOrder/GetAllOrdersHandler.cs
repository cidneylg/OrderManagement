using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Orders.PlaceOrder;

namespace OrderManagement.Application.Orders.GetOrder;

public sealed class GetAllOrdersHandler
{
    private readonly IOrderRepository _orderRepository;

    public GetAllOrdersHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<PagedResponse<OrderResponse>> HandleAsync(
        GetOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _orderRepository.GetAllOrdersPagedAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var orders = result.Orders
            .Select(order => new OrderResponse(
                order.Id,
                order.CustomerId,
                order.Status,
                order.CreatedAtUtc,
                order.Total))
            .ToList();

        return new PagedResponse<OrderResponse>(
            orders,
            query.PageNumber,
            query.PageSize,
            result.TotalCount);
    }
}