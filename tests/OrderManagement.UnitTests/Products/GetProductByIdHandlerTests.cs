using OrderManagement.Application.Products;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;
using Microsoft.Extensions.Logging.Abstractions;

namespace OrderManagement.UnitTest.Products;

public class GetProductByIdHandlerTests
{
    [Fact]
    public async Task Handle_WhenProductExists_ReturnsProductResponse()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<GetProductByIdHandler>.Instance;

        var product = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        await repository.AddProductAsync(product);

        var handler = new GetProductByIdHandler(repository, cache, logger);

        // Act
        var response = await handler.HandleAsync(product.Id);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(product.Id, response.Id);
        Assert.Equal(product.Name, response.Name);
        Assert.Equal(product.Price, response.Price);
        Assert.Equal(product.StockQuantity, response.StockQuantity);
    }

    [Fact]
    public async Task Handle_WhenProductDoesNotExist_ThrowsProductNotFoundException()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<GetProductByIdHandler>.Instance;
        var handler = new GetProductByIdHandler(repository, cache, logger);
        var missingProductId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => handler.HandleAsync(missingProductId));

        // Assert
        Assert.Equal(missingProductId, exception.ProductId);
    }

    [Fact]
    public async Task Handle_WhenProductExistsInCache_ReturnsCachedProductResponse()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<GetProductByIdHandler>.Instance;

        var cachedResponse = new ProductResponse(
            Guid.NewGuid(),
            "Cached Mechanical Keyboard",
            79.99m,
            18);

        await cache.CacheProductAsync(
            cachedResponse,
            TimeSpan.FromMinutes(1));

        var handler = new GetProductByIdHandler(repository, cache, logger);

        // Act
        var response = await handler.HandleAsync(cachedResponse.Id);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(cachedResponse.Id, response.Id);
        Assert.Equal(cachedResponse.Name, response.Name);
        Assert.Equal(cachedResponse.Price, response.Price);
        Assert.Equal(cachedResponse.StockQuantity, response.StockQuantity);
    }

    [Fact]
    public async Task Handle_WhenProductIsNotCached_StoresRepositoryResponseInCache()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<GetProductByIdHandler>.Instance;

        var product = new Product(
            "Wireless Mouse",
            49.99m,
            30);

        await repository.AddProductAsync(product);

        var handler = new GetProductByIdHandler(repository, cache, logger);

        // Act
        var response = await handler.HandleAsync(product.Id);

        var cachedResponse = await cache.GetCachedProductByIdAsync(product.Id);

        // Assert
        Assert.NotNull(response);
        Assert.NotNull(cachedResponse);
        Assert.Equal(response.Id, cachedResponse.Id);
        Assert.Equal(response.Name, cachedResponse.Name);
        Assert.Equal(response.Price, cachedResponse.Price);
        Assert.Equal(response.StockQuantity, cachedResponse.StockQuantity);
    }
}
