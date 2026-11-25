using System.Security.Cryptography.X509Certificates;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTest.Mocks;

public class MockOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = [];

    public IReadOnlyCollection<Order> Orders => _orders.AsReadOnly();
 
    public Task AddOrderAsync(
        Order order, 
        CancellationToken cancellationToken = default)
    {
        _orders.Add(order);
        
        return Task.CompletedTask;
    }
}
