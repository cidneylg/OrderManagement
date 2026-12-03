namespace OrderManagement.Application.Products;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    int StockQuantity);

