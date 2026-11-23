using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTest.Orders;

public sealed class OrderTests
{
    [Fact]
    public void LineTotal_ShouldMultiplyUnitPriceByQuantity()
    {
        // Arrange
        var item = new OrderItem(
            Guid.NewGuid(),
            "Keyboard",
            50m,
            3);

        // Act
        var lineTotal = item.LineTotal;

        // Assert
        Assert.Equal(150m, lineTotal);
    }

    [Fact]
    public void Total_ShouldSumLineTotalsOfAllItems()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        order.AddItem(
            Guid.NewGuid(),
            "Keyboard",
            50m,
            2);

        order.AddItem(
            Guid.NewGuid(),
            "Mouse",
            25m,
            3);

        // Act
        var total = order.Total;

        // Assert
        Assert.Equal(175m, total);
    }

    [Fact]
    public void Complete_ShouldThrow_WhenOrderHasNoItems()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        // Act
        var exception = Assert.Throws<InvalidOperationException>(
            () => order.Complete());

        // Assert
        Assert.Equal(
            "An order must contain at least one item.",
            exception.Message);
    }

    [Fact]
    public void Complete_ShouldSetStatusToCompleted_WhenOrderHasItems()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        order.AddItem(
            Guid.NewGuid(),
            "Keyboard",
            50m,
            1);

        // Act
        order.Complete();

        // Assert
        Assert.Equal(OrderStatus.COMPLETED, order.Status);
    }

    [Fact]
    public void OrderItem_ShouldThrow_WhenQuantityIsZero()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrderItem(
                Guid.NewGuid(),
                "Keyboard",
                50m,
                0));

        // Assert
        Assert.Equal("quantity", exception.ParamName);
    }

    [Fact]
    public void OrderItem_ShouldThrow_WhenQuantityIsNegative()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrderItem(
                Guid.NewGuid(),
                "Keyboard",
                50m,
                -1));

        // Assert
        Assert.Equal("quantity", exception.ParamName);
    }

    [Fact]
    public void OrderItem_ShouldThrow_WhenUnitPriceIsZero()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrderItem(
                Guid.NewGuid(),
                "Keyboard",
                0m,
                1));

        // Assert
        Assert.Equal("unitPrice", exception.ParamName);
    }

    [Fact]
    public void OrderItem_ShouldThrow_WhenUnitPriceIsNegative()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrderItem(
                Guid.NewGuid(),
                "Keyboard",
                -1m,
                1));

        // Assert
        Assert.Equal("unitPrice", exception.ParamName);
    }

    [Fact]
    public void OrderItem_ShouldThrow_WhenProductIdIsEmpty()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new OrderItem(
                Guid.Empty,
                "Keyboard",
                50m,
                1));

        // Assert
        Assert.Equal("productId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void OrderItem_ShouldThrow_whenProductNameIsNUllOrWhiteSpace(
        string? productName)
    {
        // Act
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => new OrderItem(
                Guid.NewGuid(),
                productName!,
                50m,
                1));

        // Assert
        Assert.Equal("productName", exception.ParamName);
    }

    [Fact]
    public void Order_ShouldThrow_WhenCustomerIdIsEmpty()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Order(Guid.Empty));

        // Assert
        Assert.Equal("customerId", exception.ParamName);
    }

    [Fact]
    public void Order_ShouldInitializeWithExpectedState()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        // Act
        var order = new Order(customerId);

        // Assert
        Assert.Equal(customerId, order.CustomerId);
        Assert.Equal(OrderStatus.PENDING, order.Status);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void AddItem_ShouldAddItemToOrder()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());
        var productId = Guid.NewGuid();

        // Act
        order.AddItem(
            productId,
            "Keyboard",
            50m,
            2);

        // Assert
        var item = Assert.Single(order.Items);

        Assert.Equal(productId, item.ProductId);
        Assert.Equal("Keyboard", item.ProductName);
        Assert.Equal(50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
    }


}
