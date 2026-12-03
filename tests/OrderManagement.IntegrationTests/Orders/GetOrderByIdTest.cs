using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;
using Xunit;

namespace OrderManagement.IntegrationTests.Orders;

public sealed class GetOrderByIdTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetOrderByIdTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetOrderById_WithExistingOrder_ReturnsOrderDetails()
    {
        // Arrange
        var customer = new Customer(
            "Order Details Customer",
            $"order-details-{Guid.NewGuid()}@example.com");

        var order = new Order(customer.Id);

        var firstProductId = Guid.NewGuid();
        var secondProductId = Guid.NewGuid();

        order.AddItem(
            firstProductId,
            "Keyboard",
            50m,
            2);

        order.AddItem(
            secondProductId,
            "Mouse",
            25m,
            1);

        order.Complete();

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Customers.Add(customer);
            dbContext.Orders.Add(order);

            await dbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/orders/{order.Id}");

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
                .ReadFromJsonAsync<OrderDetailsResponse>();

        Assert.NotNull(response);

        Assert.Equal(order.Id, response.Id);
        Assert.Equal(customer.Id, response.CustomerId);
        Assert.Equal(OrderStatus.COMPLETED, response.Status);
        Assert.Equal(order.CreatedAtUtc, response.CreatedAtUtc);
        Assert.Equal(125m, response.Total);
        Assert.Equal(2, response.Items.Count);

        var keyboard = Assert.Single(
            response.Items,
            item => item.ProductId == firstProductId);

        Assert.Equal("Keyboard", keyboard.ProductName);
        Assert.Equal(50m, keyboard.UnitPrice);
        Assert.Equal(2, keyboard.Quantity);
        Assert.Equal(100m, keyboard.LineTotal);

        var mouse = Assert.Single(
            response.Items,
            item => item.ProductId == secondProductId);

        Assert.Equal("Mouse", mouse.ProductName);
        Assert.Equal(25m, mouse.UnitPrice);
        Assert.Equal(1, mouse.Quantity);
        Assert.Equal(25m, mouse.LineTotal);
    }

    [Fact]
    public async Task GetOrderById_WithNonExistingOrder_ReturnsNotFound()
    {
        // Arrange
        var missingOrderId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/orders/{missingOrderId}");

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
    public async Task GetOrderById_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/orders/{orderId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/orders/{orderId}");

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