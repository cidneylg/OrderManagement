using OrderManagement.Application.Products;

namespace OrderManagement.UnitTest.Mocks;

internal sealed class MockProductCache : IProductCache
{
    private readonly Dictionary<Guid, ProductResponse> _cachedProducts = [];

    public Task CacheProductAsync(
        ProductResponse productResponse,
        TimeSpan expirationDuration,
        CancellationToken cancellationToken = default)
    {
        _cachedProducts[productResponse.Id] = productResponse;

        return Task.CompletedTask;
    }

    public Task<ProductResponse?> GetCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        _cachedProducts.TryGetValue
            (productId,
            out ProductResponse? cachedProduct);

        return Task.FromResult(cachedProduct);
    }

    public Task RemoveCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        _cachedProducts.Remove(productId);

        return Task.CompletedTask;
    }
}
