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

        var product = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        await repository.AddProductAsync(product);

        var handler = new DeleteProductHandler(repository);

        // Act
        var deleted = await handler.HandleAsync(product.Id);

        // Assert
        Assert.True(deleted);

        var storedProduct = await repository.GetProductByIdAsync(
            product.Id);

        Assert.Null(storedProduct);
    }

    [Fact]
    public async Task HandleAsync_WhenProductDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new DeleteProductHandler(repository);

        // Act
        var deleted = await handler.HandleAsync(
            Guid.NewGuid());

        // Assert
        Assert.False(deleted);
    }
}