namespace OrderManagement.Application.Products.CreateProduct;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    int StockQuantity);

