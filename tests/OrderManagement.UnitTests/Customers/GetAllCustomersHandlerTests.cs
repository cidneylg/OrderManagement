using OrderManagement.Application.Customers.GetCustomer;
using OrderManagement.Domain.Customers;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Customers;

public sealed class GetAllCustomersHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnRequestedPage()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Charlie",
                "charlie@example.com"));

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Alice",
                "alice@example.com"));

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Bob",
                "bob@example.com"));

        var handler = new GetAllCustomersHandler(
            customerRepository);

        var query = new GetCustomersQuery(
            PageNumber: 1,
            PageSize: 2,
            Search: null);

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

        Assert.Equal("Alice", response.Items[0].Name);
        Assert.Equal("Bob", response.Items[1].Name);
    }

    [Fact]
    public async Task HandleAsync_ShouldFilterByNameOrEmail()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Alice Smith",
                "alice@example.com"));

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Bob Jones",
                "bob@contoso.com"));

        await customerRepository.AddCustomerAsync(
            new Customer(
                "Charlie Brown",
                "charlie@example.com"));

        var handler = new GetAllCustomersHandler(
            customerRepository);

        var query = new GetCustomersQuery(
            PageNumber: 1,
            PageSize: 10,
            Search: "contoso");

        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        var customer = Assert.Single(response.Items);

        Assert.Equal("Bob Jones", customer.Name);
        Assert.Equal("bob@contoso.com", customer.Email);
        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.TotalPages);
        Assert.False(response.HasNextPage);
    }
}