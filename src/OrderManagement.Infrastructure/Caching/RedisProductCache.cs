using Microsoft.Extensions.Caching.Distributed;
using OrderManagement.Application.Products;
using System.Text.Json;

namespace OrderManagement.Infrastructure.Caching;

public sealed class RedisProductCache : IProductCache
{
    private readonly IDistributedCache _distributedCache;

    public RedisProductCache(IDistributedCache distributedCache)
    {
        _distributedCache = distributedCache;
    }

    public async Task CacheProductAsync(
        ProductResponse productResponse,
        TimeSpan expirationDuration,
        CancellationToken cancellationToken = default)
    {
        var productCacheKey = CreateCacheKey(productResponse.Id);

        var productResponseBytes =
            JsonSerializer.SerializeToUtf8Bytes(productResponse);

        var distributedCacheEntryOptions =
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expirationDuration
            };

        await _distributedCache.SetAsync(
            productCacheKey,
            productResponseBytes,
            distributedCacheEntryOptions,
            cancellationToken);
    }

    public async Task<ProductResponse?> GetCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var productCacheKey = CreateCacheKey(productId);

        var cachedProductBytes =
            await _distributedCache.GetAsync(productCacheKey, cancellationToken);

        if (cachedProductBytes is null)
        {
            return null;
        }

        var response = JsonSerializer.Deserialize<ProductResponse>(cachedProductBytes);

        return response;
    }

    public async Task RemoveCachedProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var productCacheKey = CreateCacheKey(productId);

        await _distributedCache.RemoveAsync(productCacheKey, cancellationToken);
    }

    private static string CreateCacheKey(Guid productId)
    {
        return $"product:{productId}";
    }
}
