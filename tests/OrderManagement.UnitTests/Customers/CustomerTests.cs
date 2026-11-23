using OrderManagement.Domain.Customers;

namespace OrderManagement.UnitTest.Customers;

public sealed class CustomerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Customer_ShouldThrow_WhenNameIsNullOrWhiteSpace(
        string? name)
    {
        // Act
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => new Customer(
                name!,
                "customer@example.com"));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Customer_ShouldThrow_WhenEmailIsNullOrWhiteSpace(
        string? email)
    {
        // Act
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => new Customer(
                "John Doe",
                email!));

        // Assert
        Assert.Equal("email", exception.ParamName);
    }

    [Fact]
    public void Customer_ShouldInitializeWithExpectedState()
    {
        // Arrange
        const string name = "John Doe";
        const string email = "john@example.com";

        // Act
        var customer = new Customer(name, email);

        // Assert
        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal(name, customer.Name);
        Assert.Equal(email, customer.Email);
    }
}

