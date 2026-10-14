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

}
