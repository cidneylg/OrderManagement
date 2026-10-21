using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Products;

public sealed class GetAllProductsHandlerTests
{
    [Fact]
    public async Task Handle_WhenProductsExist_ReturnsAllProducts()
    {
        // Arrange
        var repository = new MockProductRepository();

        var firstProduct = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        var secondProduct = new Product(
            "Wireless Mouse",
            39.99m,
            40);

        await repository.AddProductAsync(firstProduct);
        await repository.AddProductAsync(secondProduct);

        var handler = new GetAllProductsHandler(repository);

        // Act
        var response = await handler.HandleAsync();

        // Assert
        Assert.Equal(2, response.Count);

        Assert.Contains(
            response,
            product => product.Id == firstProduct.Id);

        Assert.Contains(
            response,
            product => product.Id == secondProduct.Id);
    }

    [Fact]
    public async Task Handle_WhenNoProductsExist_ReturnsEmptyList()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new GetAllProductsHandler(repository);

        // Act
        var response = await handler.HandleAsync();

        // Assert
        Assert.Empty(response);
    }
}
