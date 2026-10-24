using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.Products;

public sealed record CreateProductRequest(
    [Required(
        ErrorMessage = "Product name is required.")]
    [StringLength(
        200,
        MinimumLength = 1,
        ErrorMessage = "Product name must contain between 1 and 200 characters.")]    
    string Name,

    [Range(
        typeof(decimal),
        "0.01",
        "999999999999999999.99",
        ErrorMessage = "Product price must be greater than zero.")]
    decimal Price,

    [Range(
        0,
        int.MaxValue,
        ErrorMessage = "Stock quantity cannot be negative.")]
    int StockQuantity 
);

