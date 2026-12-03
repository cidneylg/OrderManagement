using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Products;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderManagement.Api.Authentication;

namespace OrderManagement.IntegrationTests.Orders;

public sealed class PlaceOrderTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PlaceOrderTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PlaceOrder_WithValidRequest_ReturnsCreatedAndPersistsWorkflow()
    {
        // Arrange
        var customer = new Customer(
            "Integration Test Customer",
            $"customer-{Guid.NewGuid()}@example.com");

        var product = new Product(
            $"Integration Test Product {Guid.NewGuid()}",
            25.99m,
            10);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Customers.Add(customer);
            dbContext.Products.Add(product);

            await dbContext.SaveChangesAsync();
        }

        const int orderedQuantity = 3;

        string adminToken;

        using (var tokenScope = _factory.Services.CreateScope())
        {
            var tokenService =
                tokenScope.ServiceProvider
                    .GetRequiredService<JwtTokenService>();

            adminToken = tokenService.CreateToken(
                "integration-test-admin",
                "Admin");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/orders");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        request.Content = JsonContent.Create(new
        {
            CustomerId = customer.Id,
            Items = new[]
            {
                new
                {
                    ProductId = product.Id,
                    Quantity = orderedQuantity
                }
            }
        });

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.Created,
            httpResponse.StatusCode);

        Assert.NotNull(httpResponse.Headers.Location);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<OrderResponse>();

        Assert.NotNull(response);

        Assert.Equal(customer.Id, response.CustomerId);
        Assert.Equal(OrderStatus.COMPLETED, response.Status);
        Assert.Equal(77.97m, response.Total);

        Assert.EndsWith(
            $"/api/orders/{response.Id}",
            httpResponse.Headers.Location.ToString(),
            StringComparison.OrdinalIgnoreCase);

        // Assert: persisted workflow
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedOrder = await assertDbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleAsync(order => order.Id == response.Id);

        var persistedProduct = await assertDbContext.Products
            .AsNoTracking()
            .SingleAsync(
                existingProduct =>
                    existingProduct.Id == product.Id);

        Assert.Equal(
            customer.Id,
            persistedOrder.CustomerId);

        Assert.Equal(
            OrderStatus.COMPLETED,
            persistedOrder.Status);

        var persistedItem =
            Assert.Single(persistedOrder.Items);

        Assert.Equal(
            product.Id,
            persistedItem.ProductId);

        Assert.Equal(
            orderedQuantity,
            persistedItem.Quantity);

        Assert.Equal(
            product.Name,
            persistedItem.ProductName);

        Assert.Equal(
            product.Price,
            persistedItem.UnitPrice);

        Assert.Equal(
            product.Price * orderedQuantity,
            persistedItem.LineTotal);

        Assert.Equal(
            7,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task SaveChanges_WhenOrderPersistenceFails_RollsBackStockUpdate()
    {
        // Arrange
        var product = new Product(
            $"Rollback Test Product {Guid.NewGuid()}",
            25.99m,
            10);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            dbContext.Products.Add(product);

            await dbContext.SaveChangesAsync();
        }

        var orderId = Guid.Empty;

        // Act
        using (var actScope = _factory.Services.CreateScope())
        {
            var dbContext =
                actScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var trackedProduct = await dbContext.Products
                .SingleAsync(existingProduct =>
                    existingProduct.Id == product.Id);

            trackedProduct.DecreaseStock(3);

            var order = new Order(Guid.NewGuid());

            order.AddItem(
                trackedProduct.Id,
                trackedProduct.Name,
                trackedProduct.Price,
                3);

            order.Complete();

            orderId = order.Id;

            dbContext.Orders.Add(order);

            await Assert.ThrowsAsync<DbUpdateException>(
                () => dbContext.SaveChangesAsync());
        }

        // Assert
        using (var assertScope = _factory.Services.CreateScope())
        {
            var dbContext =
                assertScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var persistedProduct = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(existingProduct =>
                    existingProduct.Id == product.Id);

            var orderExists = await dbContext.Orders
                .AsNoTracking()
                .AnyAsync(order => order.Id == orderId);

            Assert.Equal(10, persistedProduct.StockQuantity);
            Assert.False(orderExists);
        }
    }
}
