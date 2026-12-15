using Microsoft.Extensions.Logging.Abstractions;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.CancelOrder;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Orders;

public sealed class CancelOrderHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldCancelOrderAndRestoreStock_WhenOrderIsCompleted()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var product = new Product(
            "Keyboard",
            50m,
            10);

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            2);

        product.DecreaseStock(2);
        order.Complete();

        await productRepository.AddProductAsync(product);
        await orderRepository.AddOrderAsync(order);

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.Equal(OrderStatus.CANCELLED, response.Status);
        Assert.Equal(OrderStatus.CANCELLED, order.Status);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldNotRestoreStockAgain_WhenOrderIsAlreadyCancelled()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var product = new Product(
            "Keyboard",
            50m,
            10);

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            2);

        product.DecreaseStock(2);
        order.Complete();

        await productRepository.AddProductAsync(product);
        await orderRepository.AddOrderAsync(order);

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var command = new CancelOrderCommand(order.Id);

        await handler.HandleAsync(command);

        var stockAfterFirstCancellation =
            product.StockQuantity;

        var saveCountAfterFirstCancellation =
            unitOfWork.SaveChangesCallCount;

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.Equal(OrderStatus.CANCELLED, response.Status);

        Assert.Equal(
            stockAfterFirstCancellation,
            product.StockQuantity);

        Assert.Equal(
            saveCountAfterFirstCancellation,
            unitOfWork.SaveChangesCallCount);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenOrderDoesNotExist()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var missingOrderId = Guid.NewGuid();

        var command = new CancelOrderCommand(
            missingOrderId);

        // Act
        var exception =
            await Assert.ThrowsAsync<OrderNotFoundException>(
                () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(missingOrderId, exception.OrderId);

        Assert.Equal(
            $"Order with ID '{missingOrderId}' not found.",
            exception.Message);

        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenOrderIsPending()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var product = new Product(
            "Keyboard",
            50m,
            10);

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            2);

        await productRepository.AddProductAsync(product);
        await orderRepository.AddOrderAsync(order);

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var exception =
            await Assert.ThrowsAsync<InvalidOrderStatusTransitionException>(
                () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(order.Id, exception.OrderId);
        Assert.Equal(OrderStatus.PENDING, exception.CurrentStatus);
        Assert.Equal(OrderStatus.CANCELLED, exception.RequestedStatus);

        Assert.Equal(
            $"Order '{order.Id}' cannot transition from " +
            "'PENDING' to 'CANCELLED'.",
            exception.Message);

        Assert.Equal(OrderStatus.PENDING, order.Status);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWithoutChangingOrder_WhenProductDoesNotExist()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var missingProductId = Guid.NewGuid();

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            missingProductId,
            "Missing Product",
            50m,
            2);

        order.Complete();

        await orderRepository.AddOrderAsync(order);

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(
            $"Product '{missingProductId}' was not found.",
            exception.Message);

        Assert.Equal(OrderStatus.COMPLETED, order.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldForwardCancellationToken()
    {
        // Arrange
        var orderRepository = new MockOrderRepository();
        var productRepository = new MockProductRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<CancelOrderHandler>.Instance;

        var product = new Product(
            "Keyboard",
            50m,
            10);

        var order = new Order(Guid.NewGuid());

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            2);

        product.DecreaseStock(2);
        order.Complete();

        await productRepository.AddProductAsync(product);
        await orderRepository.AddOrderAsync(order);

        var handler = new CancelOrderHandler(
            orderRepository,
            productRepository,
            unitOfWork,
            cache,
            logger);

        var command = new CancelOrderCommand(order.Id);

        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationTokenSource.Token;

        // Act
        await handler.HandleAsync(
            command,
            cancellationToken);

        // Assert
        Assert.Equal(
            cancellationToken,
            unitOfWork.LastCancellationToken);
    }
}