using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Orders;

public sealed class GetAllOrdersHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnRequestedPage()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();

        var firstOrder = CreateCompletedOrder(
            Guid.NewGuid(),
            "Keyboard",
            50m,
            2);

        var secondOrder = CreateCompletedOrder(
            Guid.NewGuid(),
            "Mouse",
            25m,
            3);

        var thirdOrder = CreateCompletedOrder(
            Guid.NewGuid(),
            "Monitor",
            200m,
            1);

        await orderRepository.AddOrderAsync(firstOrder);
        await orderRepository.AddOrderAsync(secondOrder);
        await orderRepository.AddOrderAsync(thirdOrder);

        var handler = new GetAllOrdersHandler(
            orderRepository);

        var query = new GetOrdersQuery(
            PageNumber: 1,
            PageSize: 2);

        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Equal(2, response.Items.Count);
        Assert.Equal(1, response.PageNumber);
        Assert.Equal(2, response.PageSize);
        Assert.Equal(3, response.TotalCount);
        Assert.Equal(2, response.TotalPages);
        Assert.False(response.HasPreviousPage);
        Assert.True(response.HasNextPage);

        Assert.All(
            response.Items,
            order => Assert.Equal(
                OrderStatus.COMPLETED,
                order.Status));
    }

    private static Order CreateCompletedOrder(
        Guid customerId,
        string productName,
        decimal unitPrice,
        int quantity)
    {
        var order = new Order(customerId);

        order.AddItem(
            Guid.NewGuid(),
            productName,
            unitPrice,
            quantity);

        order.Complete();

        return order;
    }
}