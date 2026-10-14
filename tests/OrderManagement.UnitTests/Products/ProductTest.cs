using OrderManagement.Domain.Products;

namespace OrderManagement.UnitTest.Products;

public sealed class ProductTest
{
    [Fact]
    public void Constructor_WithNegativePrice_ThrowsArgumentOutOfRangeException()
    {
        //Arrange
        const string name = "Mechanical keyboard";
        const decimal price = 0.00m;
        const int stockQuantity = 5;

        //Act
        Action action = () => new Product(name, price, stockQuantity);

        //assert
        Assert.Throws<ArgumentOutOfRangeException>(action);
    }

    [Fact]
    public void Constructor_WithValidValues_CreatesProduct()
    {
        // Arrange
        const string name = "Mechanical Keyboard";
        const decimal price = 99.99m;
        const int stockQuantity = 10;

        // Act
        var product = new Product(
            name,
            price,
            stockQuantity);

        // Assert
        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal(name, product.Name);
        Assert.Equal(price, product.Price);
        Assert.Equal(stockQuantity, product.StockQuantity);
    }

    [Fact]
    public void Constructor_WithNegativeStockQuantity_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const string name = "Mechanical Keyboard";
        const decimal price = 99.99m;
        const int stockQuantity = -1;

        // Act
        Action action = () =>
            new Product(name, price, stockQuantity);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(action);
    }

}
