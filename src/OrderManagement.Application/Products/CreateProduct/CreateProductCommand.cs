namespace OrderManagement.Application.Products.CreateProduct;

public sealed record CreateProductCommand
(
    string Name,
    decimal Price,
    int StockQuantity
);
