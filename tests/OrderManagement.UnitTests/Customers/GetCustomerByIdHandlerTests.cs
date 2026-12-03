using OrderManagement.Application.Customers;
using OrderManagement.Application.Customers.GetCustomer;
using OrderManagement.Domain.Customers;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Customers;

public sealed class GetCustomerByIdHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnCustomer_WhenCustomerExists()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();

        var customer = new Customer(
            "John Doe",
            "john@example.com");

        await customerRepository.AddCustomerAsync(customer);

        var handler = new GetCustomerByIdHandler(
            customerRepository);

        // Act
        var response = await handler.HandleAsync(customer.Id);

        // Assert
        Assert.Equal(customer.Id, response.Id);
        Assert.Equal(customer.Name, response.Name);
        Assert.Equal(customer.Email, response.Email);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenCustomerDoesNotExist()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();

        var handler = new GetCustomerByIdHandler(
            customerRepository);

        var missingCustomerId = Guid.NewGuid();

        // Act
        var exception =
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => handler.HandleAsync(missingCustomerId));

        // Assert
        Assert.Equal(
            missingCustomerId,
            exception.CustomerId);

        Assert.Equal(
            $"Customer with ID '{missingCustomerId}' not found.",
            exception.Message);
    }
}