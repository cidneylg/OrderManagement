namespace OrderManagement.Application.Customers;

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    string Email);