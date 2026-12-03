using OrderManagement.Application.Orders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTest.Mocks;

public class MockOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = [];

    public IReadOnlyCollection<Order> Orders =>
        _orders.AsReadOnly();

    public Task AddOrderAsync(
        Order order,
        CancellationToken cancellationToken = default)
    {
        _orders.Add(order);

        return Task.CompletedTask;
    }

    public Task<Order?> GetOrderByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = _orders.SingleOrDefault(
            order => order.Id == id);

        return Task.FromResult(order);
    }

    public Task<(IReadOnlyList<Order> Orders, int TotalCount)>
        GetAllOrdersPagedAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var orderedOrders = _orders
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenBy(order => order.Id)
            .ToList();

        var totalCount = orderedOrders.Count;

        IReadOnlyList<Order> orders = orderedOrders
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult((orders, totalCount));
    }

    public Task<(IReadOnlyList<Order> Orders, int TotalCount)>
        GetOrdersByCustomerIdPagedAsync(
            Guid customerId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var matchingOrders = _orders
            .Where(order => order.CustomerId == customerId)
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenBy(order => order.Id)
            .ToList();

        var totalCount = matchingOrders.Count;

        IReadOnlyList<Order> orders = matchingOrders
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult((orders, totalCount));
    }

    public Task<Order?> GetOrderForUpdateAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        var order = _orders.SingleOrDefault(
            order => order.Id == id);

        return Task.FromResult(order);
    }
}