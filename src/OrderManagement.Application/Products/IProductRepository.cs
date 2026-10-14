using OrderManagement.Domain.Products;

namespace OrderManagement.Application.Products;

public interface IProductRepository
{
    Task AddProductAsync(
        Product product,
        CancellationToken cancellationToken = default );

    Task<Product?> GetProductByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default );
    


}
