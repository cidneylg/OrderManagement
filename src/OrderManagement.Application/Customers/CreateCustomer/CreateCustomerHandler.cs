using OrderManagement.Application.Common;
using OrderManagement.Domain.Customers;

namespace OrderManagement.Application.Customers.CreateCustomer;

public sealed class CreateCustomerHandler
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCustomerHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork)
    {
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CustomerResponse> HandleAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        var customer = new Customer(
            command.Name,
            command.Email);

        await _customerRepository.AddCustomerAsync(
            customer,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerResponse(
            customer.Id,
            customer.Name,
            customer.Email);
    }
}