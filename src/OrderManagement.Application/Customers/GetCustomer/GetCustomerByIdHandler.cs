using OrderManagement.Application.Customers.CreateCustomer;

namespace OrderManagement.Application.Customers.GetCustomer;

public sealed class GetCustomerByIdHandler
{
    private readonly ICustomerRepository _customerRepository;

    public GetCustomerByIdHandler(
        ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<CustomerResponse> HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(
            id,
            cancellationToken);

        if (customer is null)
        {
            throw new CustomerNotFoundException(id);
        }

        return new CustomerResponse(
            customer.Id,
            customer.Name,
            customer.Email);
    }
}