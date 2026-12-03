using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Products;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Orders;

public sealed class CancelOrderTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CancelOrderTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CancelOrder_WithCompletedOrder_ReturnsOkAndRestoresStock()
    {
        // Arrange
        var customer = new Customer(
            "Cancellation Customer",
            $"cancel-{Guid.NewGuid()}@example.com");

        var product = new Product(
            $"Cancellation Product {Guid.NewGuid()}",
            50m,
            10);

        const int orderedQuantity = 2;

        var order = CreateCompletedOrder(
            customer.Id,
            product,
            orderedQuantity);

        product.DecreaseStock(orderedQuantity);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.Add(customer);
            seedDbContext.Products.Add(product);
            seedDbContext.Orders.Add(order);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{order.Id}/cancel",
            adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<OrderResponse>();

        Assert.NotNull(response);
        Assert.Equal(order.Id, response.Id);
        Assert.Equal(customer.Id, response.CustomerId);
        Assert.Equal(OrderStatus.CANCELLED, response.Status);
        Assert.Equal(100m, response.Total);

        // Assert: persisted database state
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedOrder = await assertDbContext.Orders
            .AsNoTracking()
            .SingleAsync(
                existingOrder =>
                    existingOrder.Id == order.Id);

        var persistedProduct = await assertDbContext.Products
            .AsNoTracking()
            .SingleAsync(
                existingProduct =>
                    existingProduct.Id == product.Id);

        Assert.Equal(
            OrderStatus.CANCELLED,
            persistedOrder.Status);

        Assert.Equal(
            10,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task CancelOrder_WhenCalledTwice_DoesNotRestoreStockTwice()
    {
        // Arrange
        var customer = new Customer(
            "Idempotent Cancellation Customer",
            $"idempotent-{Guid.NewGuid()}@example.com");

        var product = new Product(
            $"Idempotent Product {Guid.NewGuid()}",
            50m,
            10);

        const int orderedQuantity = 2;

        var order = CreateCompletedOrder(
            customer.Id,
            product,
            orderedQuantity);

        product.DecreaseStock(orderedQuantity);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.Add(customer);
            seedDbContext.Products.Add(product);
            seedDbContext.Orders.Add(order);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var firstRequest = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{order.Id}/cancel",
            adminToken);

        var firstResponse =
            await _client.SendAsync(firstRequest);

        Assert.Equal(
            HttpStatusCode.OK,
            firstResponse.StatusCode);

        // Act
        using var secondRequest = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{order.Id}/cancel",
            adminToken);

        var secondResponse =
            await _client.SendAsync(secondRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            secondResponse.StatusCode);

        var response =
            await secondResponse.Content
                .ReadFromJsonAsync<OrderResponse>();

        Assert.NotNull(response);
        Assert.Equal(OrderStatus.CANCELLED, response.Status);

        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedProduct = await assertDbContext.Products
            .AsNoTracking()
            .SingleAsync(
                existingProduct =>
                    existingProduct.Id == product.Id);

        var persistedOrder = await assertDbContext.Orders
            .AsNoTracking()
            .SingleAsync(
                existingOrder =>
                    existingOrder.Id == order.Id);

        Assert.Equal(10, persistedProduct.StockQuantity);

        Assert.Equal(
            OrderStatus.CANCELLED,
            persistedOrder.Status);
    }

    [Fact]
    public async Task CancelOrder_WithNonExistingOrder_ReturnsNotFound()
    {
        // Arrange
        var missingOrderId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{missingOrderId}/cancel",
            adminToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_WithPendingOrder_ReturnsConflictAndDoesNotRestoreStock()
    {
        // Arrange
        var customer = new Customer(
            "Pending Order Customer",
            $"pending-{Guid.NewGuid()}@example.com");

        var product = new Product(
            $"Pending Order Product {Guid.NewGuid()}",
            50m,
            10);

        var order = new Order(customer.Id);

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            2);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.Add(customer);
            seedDbContext.Products.Add(product);
            seedDbContext.Orders.Add(order);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{order.Id}/cancel",
            adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.Conflict,
            httpResponse.StatusCode);

        var problemDetails =
            await httpResponse.Content
                .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problemDetails);
        Assert.Equal(
            StatusCodes.Status409Conflict,
            problemDetails.Status);

        Assert.Equal(
            "The request conflicts with the resource's current state.",
            problemDetails.Title);

        Assert.Equal(
            $"Order '{order.Id}' cannot transition from " +
            "'PENDING' to 'CANCELLED'.",
            problemDetails.Detail);

        // Assert: no state was changed
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedOrder = await assertDbContext.Orders
            .AsNoTracking()
            .SingleAsync(
                existingOrder =>
                    existingOrder.Id == order.Id);

        var persistedProduct = await assertDbContext.Products
            .AsNoTracking()
            .SingleAsync(
                existingProduct =>
                    existingProduct.Id == product.Id);

        Assert.Equal(
            OrderStatus.PENDING,
            persistedOrder.Status);

        Assert.Equal(
            10,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task CancelOrder_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var response = await _client.PostAsync(
            $"/api/orders/{orderId}/cancel",
            content: null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            $"/api/orders/{orderId}/cancel",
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
        Product product,
        int quantity)
    {
        var order = new Order(customerId);

        order.AddItem(
            product.Id,
            product.Name,
            product.Price,
            quantity);

        order.Complete();

        return order;
    }

    private static HttpRequestMessage CreateAuthenticatedRequest(
        HttpMethod method,
        string requestUri,
        string token)
    {
        var request = new HttpRequestMessage(
            method,
            requestUri);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        return request;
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