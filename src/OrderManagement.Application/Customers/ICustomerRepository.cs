using OrderManagement.Domain.Customers;

namespace OrderManagement.Application.Customers;

public interface ICustomerRepository
{
    Task AddCustomerAsync(
        Customer customer,
        CancellationToken cancellationToken = default);

    Task<Customer?> GetCustomerByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Customer> Customers, int TotalCount)>
        GetAllCustomersPagedAsync(
            int pageNumber,
            int pageSize,
            string? search,
            CancellationToken cancellationToken = default);
}