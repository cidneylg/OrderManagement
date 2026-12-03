using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.Orders;

public sealed record PlaceOrderRequest(
    [Required(
        ErrorMessage = "Customer ID is required.")]
    Guid CustomerId,

    [Required(
        ErrorMessage = "At least one order item is required.")]
    [MinLength(
        1,
        ErrorMessage = "At least one order item is required.")]
    IReadOnlyList<PlaceOrderItemRequest> Items);

public sealed record PlaceOrderItemRequest(
    [Required(
        ErrorMessage = "Product ID is required.")]
    Guid ProductId,

    [Range(
        1,
        int.MaxValue,
        ErrorMessage = "Quantity must be greater than zero.")]
    int Quantity);