using OrderManagement.Application.Common.Exceptions;

namespace OrderManagement.Application.Orders;

public sealed class InsufficientStockException : ConflictException
{
    public InsufficientStockException(
        Guid productId,
        int requestedQuantity,
        int availableQuantity)
        : base(
            $"Product '{productId}' has insufficient stock. " +
            $"Requested: {requestedQuantity}; " +
            $"available: {availableQuantity}.")
    {
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
        AvailableQuantity = availableQuantity;
    }

    public Guid ProductId { get; }

    public int RequestedQuantity { get; }

    public int AvailableQuantity { get; }
}