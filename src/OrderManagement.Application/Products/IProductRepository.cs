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
    
    Task<IReadOnlyList<Product>> GetAllProductsAsync(
        CancellationToken cancellationToken = default );

    Task<Product?> GetProductForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    void DeleteProduct(Product product);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
    


}
