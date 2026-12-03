namespace OrderManagement.Application.Customers.GetCustomer;

public sealed record GetCustomersQuery(
    int PageNumber,
    int PageSize,
    string? Search);