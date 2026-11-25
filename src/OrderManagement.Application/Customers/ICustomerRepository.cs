using OrderManagement.Domain.Customers;

namespace OrderManagement.Application.Customers;

public interface ICustomerRepository
{
    Task<Customer?> GetCustomerByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    
}
