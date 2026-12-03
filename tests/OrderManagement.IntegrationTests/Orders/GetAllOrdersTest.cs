using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.PlaceOrder;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;
using Xunit;

namespace OrderManagement.IntegrationTests.Orders;

public sealed class GetAllOrdersTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetAllOrdersTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllOrders_WithValidPagination_ReturnsRequestedPage()
    {
        // Arrange
        var customer = new Customer(
            "Order List Customer",
            $"order-list-{Guid.NewGuid()}@example.com");

        var firstOrder = CreateCompletedOrder(
            customer.Id,
            "Keyboard",
            50m,
            2);

        var secondOrder = CreateCompletedOrder(
            customer.Id,
            "Mouse",
            25m,
            1);

        var thirdOrder = CreateCompletedOrder(
            customer.Id,
            "Monitor",
            200m,
            1);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Customers.Add(customer);

            dbContext.Orders.AddRange(
                firstOrder,
                secondOrder,
                thirdOrder);

            await dbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/orders?pageNumber=1&pageSize=2");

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
        Assert.Equal(2, response.PageSize);
        Assert.True(response.TotalCount >= 3);
        Assert.Equal(2, response.Items.Count);
        Assert.False(response.HasPreviousPage);
        Assert.True(response.HasNextPage);

        Assert.All(
            response.Items,
            order =>
            {
                Assert.NotEqual(Guid.Empty, order.Id);
                Assert.NotEqual(Guid.Empty, order.CustomerId);
                Assert.True(order.Total > 0);
            });
    }

    [Fact]
    public async Task GetAllOrders_WithInvalidPagination_ClampsValues()
    {
        // Arrange
        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/orders?pageNumber=0&pageSize=500");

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
        Assert.Equal(100, response.PageSize);
    }

    [Fact]
    public async Task GetAllOrders_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/orders?pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAllOrders_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/orders?pageNumber=1&pageSize=10");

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