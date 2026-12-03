using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Customers;
using OrderManagement.Application.Orders.PlaceOrder;

namespace OrderManagement.Application.Orders.GetOrder;

public sealed class GetOrdersByCustomerIdHandler
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IOrderRepository _orderRepository;

    public GetOrdersByCustomerIdHandler(
        ICustomerRepository customerRepository,
        IOrderRepository orderRepository)
    {
        _customerRepository = customerRepository;
        _orderRepository = orderRepository;
    }

    public async Task<PagedResponse<OrderResponse>> HandleAsync(
        Guid customerId,
        GetOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        var customer =
            await _customerRepository.GetCustomerByIdAsync(
                customerId,
                cancellationToken);

        if (customer is null)
        {
            throw new CustomerNotFoundException(customerId);
        }

        var result =
            await _orderRepository.GetOrdersByCustomerIdPagedAsync(
                customerId,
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