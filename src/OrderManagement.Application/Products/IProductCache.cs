namespace OrderManagement.Application.Products;

public interface IProductCache
{
    Task<ProductResponse?> GetCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default);

    Task CacheProductAsync(
        ProductResponse productResponse,
        TimeSpan expirationDuration,
        CancellationToken cancellationToken = default);

    Task RemoveCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default);
}
