namespace OrderManagement.Application.Customers.CreateCustomer;

public sealed record CreateCustomerCommand(
    string Name,
    string Email);