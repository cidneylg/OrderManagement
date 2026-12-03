using OrderManagement.Application.Common.Exceptions;

namespace OrderManagement.Application.Products;

public sealed class ProductNotFoundException : NotFoundException
{
    public ProductNotFoundException(Guid productId)
        : base($"Product with ID '{productId}' not found.")
    {
        ProductId = productId;
    }

    public Guid ProductId { get; }
}
