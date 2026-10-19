namespace OrderManagement.Api.Products;

public sealed record CreateProductRequest(
    string Name,
    decimal Price,
    int StockQuantity );

