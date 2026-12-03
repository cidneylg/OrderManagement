using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Application.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Products;

public sealed class CreateProductHandlerTest
{
    [Fact]
    public async Task HandleAsync_WithValidCommand_CreatesProduct()
    {
        //Arrange
        var repository = new MockProductRepository();
        var handler = new CreateProductHandler(repository);
        var command = new CreateProductCommand(
            "Mechanical Keyboard",
            99.99m,
            10);
        
        //Act
        ProductResponse response = await handler.HandleAsync(command);

        //Assert
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(command.Name, response.Name);
        Assert.Equal(command.Price, response.Price);
        Assert.Equal(command.StockQuantity, response.StockQuantity);

        var storedProduct = await repository.GetProductByIdAsync(response.Id);

        Assert.NotNull(storedProduct);
        Assert.Equal(response.Id, storedProduct.Id);
        Assert.Equal(command.Name, storedProduct.Name);
        Assert.Equal(command.Price, storedProduct.Price);
        Assert.Equal(command.StockQuantity, storedProduct.StockQuantity);

    }

    [Fact]
    public async Task HandleAsync_WithInvalidPrice_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new CreateProductHandler(repository);

        var command = new CreateProductCommand(
            "Mechanical Keyboard",
            0m,
            10);

        // Act
        async Task Action()
        {
            await handler.HandleAsync(command);
        }

        // Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            Action);
    }

}
