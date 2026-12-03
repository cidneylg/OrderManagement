using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Orders;

public sealed class GetOrderByIdHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnOrder_WhenOrderExists()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            Guid.NewGuid(),
            "Keyboard",
            50m,
            2);

        order.Complete();

        await orderRepository.AddOrderAsync(order);

        var handler = new GetOrderByIdHandler(
            orderRepository);

        // Act
        var response = await handler.HandleAsync(order.Id);

        // Assert
        Assert.Equal(order.Id, response.Id);
        Assert.Equal(order.CustomerId, response.CustomerId);
        Assert.Equal(OrderStatus.COMPLETED, response.Status);
        Assert.Equal(order.CreatedAtUtc, response.CreatedAtUtc);
        Assert.Equal(100m, response.Total);

        var item = Assert.Single(response.Items);

        Assert.Equal("Keyboard", item.ProductName);
        Assert.Equal(50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(100m, item.LineTotal);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenOrderDoesNotExist()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();

        var handler = new GetOrderByIdHandler(
            orderRepository);

        var missingOrderId = Guid.NewGuid();

        // Act
        var exception =
            await Assert.ThrowsAsync<OrderNotFoundException>(
                () => handler.HandleAsync(missingOrderId));

        // Assert
        Assert.Equal(missingOrderId, exception.OrderId);

        Assert.Equal(
            $"Order with ID '{missingOrderId}' not found.",
            exception.Message);
    }
}