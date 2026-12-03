using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Customers;

public sealed class GetOrdersByCustomerIdTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetOrdersByCustomerIdTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetOrdersByCustomerId_WithExistingCustomer_ReturnsOnlyCustomersOrders()
    {
        // Arrange
        var requestedCustomer = new Customer(
            "Requested Customer",
            $"requested-{Guid.NewGuid()}@example.com");

        var otherCustomer = new Customer(
            "Other Customer",
            $"other-{Guid.NewGuid()}@example.com");

        var firstRequestedOrder = CreateCompletedOrder(
            requestedCustomer.Id,
            "Keyboard",
            50m,
            2);

        var secondRequestedOrder = CreateCompletedOrder(
            requestedCustomer.Id,
            "Mouse",
            25m,
            1);

        var otherCustomerOrder = CreateCompletedOrder(
            otherCustomer.Id,
            "Monitor",
            200m,
            1);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Customers.AddRange(
                requestedCustomer,
                otherCustomer);

            dbContext.Orders.AddRange(
                firstRequestedOrder,
                secondRequestedOrder,
                otherCustomerOrder);

            await dbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{requestedCustomer.Id}/orders" +
            "?pageNumber=1&pageSize=10");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<
                    PagedResponse<OrderResponse>>();

        Assert.NotNull(response);

        Assert.Equal(1, response.PageNumber);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(2, response.TotalCount);
        Assert.Equal(2, response.Items.Count);
        Assert.Equal(1, response.TotalPages);
        Assert.False(response.HasPreviousPage);
        Assert.False(response.HasNextPage);

        Assert.All(
            response.Items,
            order => Assert.Equal(
                requestedCustomer.Id,
                order.CustomerId));

        Assert.Contains(
            response.Items,
            order => order.Id == firstRequestedOrder.Id);

        Assert.Contains(
            response.Items,
            order => order.Id == secondRequestedOrder.Id);

        Assert.DoesNotContain(
            response.Items,
            order => order.Id == otherCustomerOrder.Id);
    }

    [Fact]
    public async Task GetOrdersByCustomerId_WithExistingCustomerAndNoOrders_ReturnsEmptyPage()
    {
        // Arrange
        var customer = new Customer(
            "Customer Without Orders",
            $"no-orders-{Guid.NewGuid()}@example.com");

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Customers.Add(customer);

            await dbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{customer.Id}/orders" +
            "?pageNumber=1&pageSize=10");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<
                    PagedResponse<OrderResponse>>();

        Assert.NotNull(response);
        Assert.Empty(response.Items);
        Assert.Equal(0, response.TotalCount);
        Assert.Equal(0, response.TotalPages);
        Assert.False(response.HasPreviousPage);
        Assert.False(response.HasNextPage);
    }

    [Fact]
    public async Task GetOrdersByCustomerId_WithNonExistingCustomer_ReturnsNotFound()
    {
        // Arrange
        var missingCustomerId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{missingCustomerId}/orders");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersByCustomerId_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/customers/{customerId}/orders");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersByCustomerId_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{customerId}/orders");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                customerToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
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

    private string CreateToken(
        string subject,
        string role)
    {
        using var scope = _factory.Services.CreateScope();

        var tokenService =
            scope.ServiceProvider
                .GetRequiredService<JwtTokenService>();

        return tokenService.CreateToken(
            subject,
            role);
    }
}