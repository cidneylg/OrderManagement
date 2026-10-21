namespace OrderManagement.Api.Products;

public sealed record UpdateProductRequest(
    string Name,
    decimal Price,
    int StockQuantity);

