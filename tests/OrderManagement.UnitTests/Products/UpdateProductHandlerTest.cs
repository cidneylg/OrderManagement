using OrderManagement.UnitTest.Mocks;
using OrderManagement.Domain.Products;
using OrderManagement.Application.Products;
using OrderManagement.Application.Products.UpdateProduct;
namespace OrderManagement.UnitTest.Products;

public class UpdateProductHandlerTest
{
    [Fact]
    public async Task HandleAsync_WhenProductExists_UpdatesProduct()
    {
        // Arrange
        var repository = new MockProductRepository();

        var product = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        await repository.AddProductAsync(product);

        var handler = new UpdateProductHandler(repository);

        var command = new UpdateProductCommand(
            product.Id,
            "Wireless Keyboard",
            69.99m,
            30);

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(product.Id, response.Id);
        Assert.Equal("Wireless Keyboard", response.Name);
        Assert.Equal(69.99m, response.Price);
        Assert.Equal(30, response.StockQuantity);

        var storedProduct = await repository.GetProductByIdAsync(
            product.Id);

        Assert.NotNull(storedProduct);
        Assert.Equal("Wireless Keyboard", storedProduct.Name);
        Assert.Equal(69.99m, storedProduct.Price);
        Assert.Equal(30, storedProduct.StockQuantity);
    }

    [Fact]
    public async Task HandleAsync_WhenProductDoesNotExist_ReturnsNull()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new UpdateProductHandler(repository);

        var command = new UpdateProductCommand(
            Guid.NewGuid(),
            "Wireless Keyboard",
            69.99m,
            30);

        // Act
        //var response = await handler.HandleAsync(command);

        // Assert
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => handler.HandleAsync(command));

        Assert.Equal(command.Id, exception.ProductId);
    }
}
