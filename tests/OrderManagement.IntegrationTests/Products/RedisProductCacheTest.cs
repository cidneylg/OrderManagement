using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Products;

namespace OrderManagement.IntegrationTests.Products;

public sealed class RedisProductCacheTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RedisProductCacheTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CacheProduct_StoreRetrieveAndRemove_WorksCorrectly()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var cache = scope.ServiceProvider
            .GetRequiredService<IProductCache>();

        var product = new ProductResponse(
            Guid.NewGuid(),
            "Redis Test Product",
            149.99m,
            20);

        // Act and Assert: Cache miss
        var missingProduct =
            await cache.GetCachedProductByIdAsync(product.Id);

        Assert.Null(missingProduct);

        // Act: Store product
        await cache.CacheProductAsync(
            product,
            TimeSpan.FromMinutes(1));

        // Assert: Cache hit
        var cachedProduct =
            await cache.GetCachedProductByIdAsync(product.Id);

        Assert.NotNull(cachedProduct);
        Assert.Equal(product, cachedProduct);

        // Act: Remove product
        await cache.RemoveCachedProductByIdAsync(product.Id);

        // Assert: Cache miss after removal
        var removedProduct =
            await cache.GetCachedProductByIdAsync(product.Id);

        Assert.Null(removedProduct);
    }

    [Fact]
    public async Task CacheProduct_WhenExpirationPasses_ReturnsNull()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var cache = scope.ServiceProvider
            .GetRequiredService<IProductCache>();

        var product = new ProductResponse(
            Guid.NewGuid(),
            "Expiring Redis Product",
            99.99m,
            5);

        // Act
        await cache.CacheProductAsync(
            product,
            TimeSpan.FromSeconds(1));

        // Assert: Product initially cached
        var cachedProduct =
            await cache.GetCachedProductByIdAsync(product.Id);

        Assert.NotNull(cachedProduct);

        // Wait for expiration
        await Task.Delay(TimeSpan.FromSeconds(2));

        // Assert: Product expired
        var expiredProduct =
            await cache.GetCachedProductByIdAsync(product.Id);

        Assert.Null(expiredProduct);
    }
}