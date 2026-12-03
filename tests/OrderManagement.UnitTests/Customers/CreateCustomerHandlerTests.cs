using OrderManagement.Application.Customers.CreateCustomer;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Customers;

public sealed class CreateCustomerHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldCreateCustomer_WhenRequestIsValid()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var unitOfWork = new MockUnitOfWork();

        var handler = new CreateCustomerHandler(
            customerRepository,
            unitOfWork);

        var command = new CreateCustomerCommand(
            "John Doe",
            "john@example.com");

        // Act
        var response = await handler.HandleAsync(command);

        // Assert
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("John Doe", response.Name);
        Assert.Equal("john@example.com", response.Email);

        var storedCustomer =
            await customerRepository.GetCustomerByIdAsync(response.Id);

        Assert.NotNull(storedCustomer);
        Assert.Equal(response.Id, storedCustomer.Id);
        Assert.Equal(response.Name, storedCustomer.Name);
        Assert.Equal(response.Email, storedCustomer.Email);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldForwardCancellationToken()
    {
        // Arrange
        var customerRepository = new MockCustomerRepository();
        var unitOfWork = new MockUnitOfWork();

        var handler = new CreateCustomerHandler(
            customerRepository,
            unitOfWork);

        var command = new CreateCustomerCommand(
            "John Doe",
            "john@example.com");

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