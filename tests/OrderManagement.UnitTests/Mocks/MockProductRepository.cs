using OrderManagement.Application.Products;
using OrderManagement.Domain.Products;

namespace OrderManagement.UnitTest.Mocks;

internal sealed class MockProductRepository : IProductRepository
{
    private readonly List<Product> _products = [];

    public Task AddProductAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        _products.Add(product);

        return Task.CompletedTask;
    }

    public Task<Product?> GetProductByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        Product? product = _products
            .SingleOrDefault(product => product.Id == id);

        return Task.FromResult(product);
    }

    public Task<IReadOnlyList<Product>> GetAllProductsAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Product> products = _products.ToList();

        return Task.FromResult(products);
    }

    public async Task<Product?> GetProductForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await GetProductByIdAsync(id, cancellationToken);
    }

    public void DeleteProduct(Product product)
    {
        _products.Remove(product);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
