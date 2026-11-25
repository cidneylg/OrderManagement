using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Orders.PlaceOrder;
using OrderManagement.Domain.Products;
using OrderManagement.Domain.Customers;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;
using Xunit;

namespace OrderManagement.IntegrationTests.Orders;

public sealed class PlaceOrderTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PlaceOrderTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PlaceOrder_WithValidCommand_PersistsOrderItemsAndStockUpdate()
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

        var command = new PlaceOrderCommand(
            customer.Id,
            new[]
            {
                new PlaceOrderItem(
                    product.Id,
                    orderedQuantity)
            });

        OrderResponse response;

        // Act
        using (var actScope = _factory.Services.CreateScope())
        {
            var handler =
                actScope.ServiceProvider
                    .GetRequiredService<PlaceOrderHandler>();

            response = await handler.HandleAsync(command);
        }

        // Assert
        using (var assertScope = _factory.Services.CreateScope())
        {
            var dbContext =
                assertScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var persistedOrder = await dbContext.Orders
                .AsNoTracking()
                .Include(order => order.Items)
                .SingleAsync(order => order.Id == response.Id);

            var persistedProduct = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(product => product.Id == command.Items.Single().ProductId);

            Assert.Equal(
                customer.Id,
                persistedOrder.CustomerId);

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
                7,
                persistedProduct.StockQuantity);
        }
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
