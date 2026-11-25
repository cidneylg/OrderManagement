using OrderManagement.Application.Customers;
using OrderManagement.Domain.Customers;

namespace OrderManagement.UnitTest.Mocks;

internal sealed class MockCustomerRepository
    : ICustomerRepository
{
    private readonly List<Customer> _customers = [];

    public Task AddCustomerAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        _customers.Add(customer);

        return Task.CompletedTask;
    }

    public Task<Customer?> GetCustomerByIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default)
    {
        var customer = _customers.SingleOrDefault(
            customer => customer.Id == id);

        return Task.FromResult(customer);
    }
}
