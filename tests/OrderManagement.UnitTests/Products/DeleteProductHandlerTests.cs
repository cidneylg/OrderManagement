using Microsoft.Extensions.Logging.Abstractions;
using OrderManagement.Application.Products;
using OrderManagement.Application.Products.DeleteProduct;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Products;

public sealed class DeleteProductHandlerTest
{
    [Fact]
    public async Task HandleAsync_WhenProductExists_DeletesProduct()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<DeleteProductHandler>.Instance;

        var product = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        await repository.AddProductAsync(product);

        var handler = new DeleteProductHandler(
            repository,
            cache,
            logger);

        // Act
        await handler.HandleAsync(product.Id);

        // Assert
        var storedProduct = await repository.GetProductByIdAsync(
            product.Id);

        Assert.Null(storedProduct);
    }

    [Fact]
    public async Task HandleAsync_WhenProductDoesNotExist_ThrowsProductNotFoundException()
    {
        // Arrange
        var repository = new MockProductRepository();
        var cache = new MockProductCache();
        var logger = NullLogger<DeleteProductHandler>.Instance;

        var handler = new DeleteProductHandler(
            repository,
            cache,
            logger);

        var missingProductId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => handler.HandleAsync(missingProductId));

        // Assert
        Assert.Equal(missingProductId, exception.ProductId);
    }
}