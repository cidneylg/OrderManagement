using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

public interface IOrderRepository
{
    Task AddOrderAsync(
        Order order,
        CancellationToken cancellationToken = default);
}
