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

    public Task<(IReadOnlyList<Customer> Customers, int TotalCount)>
    GetAllCustomersPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
{
    IEnumerable<Customer> query = _customers;

    if (!string.IsNullOrWhiteSpace(search))
    {
        query = query.Where(customer =>
            customer.Name.Contains(
                search,
                StringComparison.OrdinalIgnoreCase) ||
            customer.Email.Contains(
                search,
                StringComparison.OrdinalIgnoreCase));
    }

    var matchingCustomers = query
        .OrderBy(customer => customer.Name)
        .ThenBy(customer => customer.Id)
        .ToList();

    var totalCount = matchingCustomers.Count;

    IReadOnlyList<Customer> customers = matchingCustomers
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToList();

    return Task.FromResult((customers, totalCount));
}
}
