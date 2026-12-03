using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Customers.CreateCustomer;

namespace OrderManagement.Application.Customers.GetCustomer;

public sealed class GetAllCustomersHandler
{
    private readonly ICustomerRepository _customerRepository;

    public GetAllCustomersHandler(
        ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<PagedResponse<CustomerResponse>> HandleAsync(
        GetCustomersQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _customerRepository.GetAllCustomersPagedAsync(
            query.PageNumber,
            query.PageSize,
            query.Search,
            cancellationToken);

        var items = result.Customers
            .Select(customer => new CustomerResponse(
                customer.Id,
                customer.Name,
                customer.Email))
            .ToList();

        return new PagedResponse<CustomerResponse>(
            items,
            query.PageNumber,
            query.PageSize,
            result.TotalCount);
    }
}