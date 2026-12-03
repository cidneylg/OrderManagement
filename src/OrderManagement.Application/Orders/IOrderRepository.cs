using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

public interface IOrderRepository
{
    Task AddOrderAsync(
        Order order,
        CancellationToken cancellationToken = default);

    Task<Order?> GetOrderByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Order> Orders, int TotalCount)>
        GetAllOrdersPagedAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Order> Orders, int TotalCount)>
        GetOrdersByCustomerIdPagedAsync(
            Guid customerId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

    Task<Order?> GetOrderForUpdateAsync(
    Guid id,
    CancellationToken cancellationToken = default);
}
