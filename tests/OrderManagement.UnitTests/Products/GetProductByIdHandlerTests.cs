using OrderManagement.Application.Products;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Products;

public class GetProductByIdHandlerTests
{
    [Fact]
    public async Task Handle_WhenProductExists_ReturnsProductResponse()
    {
        // Arrange
        var repository = new MockProductRepository();

        var product = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        await repository.AddProductAsync(product);

        var handler = new GetProductByIdHandler(repository);

        // Act
        var response = await handler.HandleAsync(product.Id);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(product.Id, response.Id);
        Assert.Equal(product.Name, response.Name);
        Assert.Equal(product.Price, response.Price);
        Assert.Equal( product.StockQuantity, response.StockQuantity);
    }

    [Fact]
    public async Task Handle_WhenProductDoesNotExist_ReturnsNull()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new GetProductByIdHandler(repository);

        var missingProductId = Guid.NewGuid();

        // Act
        //var response = await handler.HandleAsync(missingProductId);

        // Assert
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => handler.HandleAsync(missingProductId));

        Assert.Equal(missingProductId, exception.ProductId);
    }
}
