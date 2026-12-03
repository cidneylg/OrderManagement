using OrderManagement.Application.Common.Exceptions;

namespace OrderManagement.Application.Customers;

public sealed class CustomerNotFoundException : NotFoundException
{
    public CustomerNotFoundException(Guid customerId)
        : base($"Customer with ID '{customerId}' not found.")
    {
        CustomerId = customerId;
    }

    public Guid CustomerId { get; }
}