namespace OrderManagement.Application.Products;

public sealed record GetProductsQuery(
    int PageNumber,
    int PageSize,
    string? Search);
