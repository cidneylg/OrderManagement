namespace OrderManagement.Application.Orders.GetOrder;

public sealed record GetOrdersQuery(
    int PageNumber,
    int PageSize);