using OrderManagement.Application.Customers;
using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Orders;

public sealed class GetOrdersByCustomerIdHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnOnlyOrdersForCustomer()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var orderRepository = new MockOrderRepository();

        var requestedCustomer = new Customer(
            "John Doe",
            "john@example.com");

        var otherCustomer = new Customer(
            "Jane Doe",
            "jane@example.com");

        await customerRepository.AddCustomerAsync(requestedCustomer);
        await customerRepository.AddCustomerAsync(otherCustomer);

        var requestedCustomerOrder = CreateCompletedOrder(
            requestedCustomer.Id,
            "Keyboard",
            50m,
            2);

        var otherCustomerOrder = CreateCompletedOrder(
            otherCustomer.Id,
            "Mouse",
            25m,
            1);

        await orderRepository.AddOrderAsync(
            requestedCustomerOrder);

        await orderRepository.AddOrderAsync(
            otherCustomerOrder);

        var handler = new GetOrdersByCustomerIdHandler(
            customerRepository,
            orderRepository);

        var query = new GetOrdersQuery(
            PageNumber: 1,
            PageSize: 10);

        // Act
        var response = await handler.HandleAsync(
            requestedCustomer.Id,
            query);

        // Assert
        var order = Assert.Single(response.Items);

        Assert.Equal(requestedCustomerOrder.Id, order.Id);
        Assert.Equal(requestedCustomer.Id, order.CustomerId);
        Assert.Equal(100m, order.Total);
        Assert.Equal(1, response.TotalCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnEmptyPage_WhenCustomerHasNoOrders()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var orderRepository = new MockOrderRepository();

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        await customerRepository.AddCustomerAsync(customer);

        var handler = new GetOrdersByCustomerIdHandler(
            customerRepository,
            orderRepository);

        var query = new GetOrdersQuery(
            PageNumber: 1,
            PageSize: 10);

        // Act
        var response = await handler.HandleAsync(
            customer.Id,
            query);

        // Assert
        Assert.Empty(response.Items);
        Assert.Equal(0, response.TotalCount);
        Assert.Equal(0, response.TotalPages);
        Assert.False(response.HasPreviousPage);
        Assert.False(response.HasNextPage);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenCustomerDoesNotExist()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var orderRepository = new MockOrderRepository();

        var handler = new GetOrdersByCustomerIdHandler(
            customerRepository,
            orderRepository);

        var missingCustomerId = Guid.NewGuid();

        var query = new GetOrdersQuery(
            PageNumber: 1,
            PageSize: 10);

        // Act
        var exception =
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => handler.HandleAsync(
                    missingCustomerId,
                    query));

        // Assert
        Assert.Equal(
            missingCustomerId,
            exception.CustomerId);

        Assert.Equal(
            $"Customer with ID '{missingCustomerId}' not found.",
            exception.Message);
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