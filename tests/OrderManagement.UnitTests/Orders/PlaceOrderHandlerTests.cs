using Microsoft.Extensions.Logging.Abstractions;
using OrderManagement.Application.Orders.PlaceOrder;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;
using OrderManagement.Application.Customers;
using OrderManagement.Application.Products;
using OrderManagement.Application.Orders;

namespace OrderManagement.UnitTest.Orders;

public sealed class PlaceOrderHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldPlaceOrder_WhenRequestIsValid()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var product = new Product(
            "Keyboard",
            50m,
            10);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    product.Id,
                    2)
            ]);

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.Equal(customer.Id, response.CustomerId);
        Assert.Equal(OrderStatus.COMPLETED, response.Status);
        Assert.Equal(100m, response.Total);

        var storedOrder = Assert.Single(orderRepository.Orders);

        Assert.Equal(response.Id, storedOrder.Id);
        Assert.Equal(customer.Id, storedOrder.CustomerId);
        Assert.Equal(OrderStatus.COMPLETED, storedOrder.Status);
        Assert.Equal(100m, storedOrder.Total);

        Assert.Equal(8, product.StockQuantity);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenCustomerDoesNotExist()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var product = new Product(
            "Keyboard",
            50m,
            10);

        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var missingCustomerId = Guid.NewGuid();

        var command = new PlaceOrderCommand(
            missingCustomerId,
            [
                new PlaceOrderItem(
                    product.Id,
                    2)
            ]);

        // Act
        var exception = await Assert.ThrowsAsync<CustomerNotFoundException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(
            $"Customer with ID '{missingCustomerId}' not found.",
            exception.Message);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenProductDoesNotExist()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        await customerRepository.AddCustomerAsync(customer);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var missingProductId = Guid.NewGuid();

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    missingProductId,
                    2)
            ]);

        // Act
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(
            $"Product with ID '{missingProductId}' not found.",
            exception.Message);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenStockIsInsufficient()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var product = new Product(
            "Keyboard",
            50m,
            1);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    product.Id,
                    2)
            ]);

        // Act
        var exception = await Assert.ThrowsAsync<InsufficientStockException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(
            $"Product '{product.Id}' has insufficient stock. " +
            $"Requested: 2; " +
            $"available: 1.",
            exception.Message);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(1, product.StockQuantity);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenOrderHasNoItems()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        await customerRepository.AddCustomerAsync(customer);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            []);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal(
            "An order must contain at least one item.",
            exception.Message);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenQuantityIsZero()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var product = new Product(
            "Keyboard",
            50m,
            10);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    product.Id,
                    0)
            ]);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal("quantity", exception.ParamName);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenQuantityIsNegative()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var product = new Product(
            "Keyboard",
            50m,
            10);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    product.Id,
                    -1)
            ]);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.HandleAsync(command));

        // Assert
        Assert.Equal("quantity", exception.ParamName);

        Assert.Empty(orderRepository.Orders);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldPlaceOrder_WithMultipleProducts()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var keyboard = new Product(
            "Keyboard",
            50m,
            10);

        var mouse = new Product(
            "Mouse",
            25m,
            20);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(keyboard);
        await productRepository.AddProductAsync(mouse);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    keyboard.Id,
                    2),

                new PlaceOrderItem(
                    mouse.Id,
                    3)
            ]);

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.Equal(OrderStatus.COMPLETED, response.Status);
        Assert.Equal(175m, response.Total);

        var storedOrder = Assert.Single(orderRepository.Orders);

        Assert.Equal(2, storedOrder.Items.Count);
        Assert.Equal(175m, storedOrder.Total);

        Assert.Equal(8, keyboard.StockQuantity);
        Assert.Equal(17, mouse.StockQuantity);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldForwardCancellationToken()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var productRepository = new MockProductRepository();
        var orderRepository = new MockOrderRepository();
        var unitOfWork = new MockUnitOfWork();
        var cache = new MockProductCache();
        var logger = NullLogger<PlaceOrderHandler>.Instance;

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        var product = new Product(
            "Keyboard",
            50m,
            10);

        await customerRepository.AddCustomerAsync(customer);
        await productRepository.AddProductAsync(product);

        var handler = new PlaceOrderHandler(
            unitOfWork,
            customerRepository,
            productRepository,
            orderRepository,
            cache,
            logger);

        var command = new PlaceOrderCommand(
            customer.Id,
            [
                new PlaceOrderItem(
                    product.Id,
                    2)
            ]);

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