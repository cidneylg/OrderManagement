using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Products;
using OrderManagement.Domain.Products;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Products;

public sealed class UpdateProductTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public UpdateProductTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UpdateProduct_WithValidRequest_ReturnsOkAndPersistsChanges()
    {
        // Arrange
        var product = new Product(
            $"Product To Update {Guid.NewGuid()}",
            25.99m,
            10);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Products.Add(product);

            await seedDbContext.SaveChangesAsync();
        }

        const string updatedName = "Updated Product";
        const decimal updatedPrice = 49.99m;
        const int updatedStockQuantity = 25;

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{product.Id}",
            adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = updatedName,
            Price = updatedPrice,
            StockQuantity = updatedStockQuantity
        });

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(response);
        Assert.Equal(product.Id, response.Id);
        Assert.Equal(updatedName, response.Name);
        Assert.Equal(updatedPrice, response.Price);

        Assert.Equal(
            updatedStockQuantity,
            response.StockQuantity);

        // Assert: persisted database state
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedProduct =
            await assertDbContext.Products
                .AsNoTracking()
                .SingleAsync(
                    existingProduct =>
                        existingProduct.Id == product.Id);

        Assert.Equal(
            updatedName,
            persistedProduct.Name);

        Assert.Equal(
            updatedPrice,
            persistedProduct.Price);

        Assert.Equal(
            updatedStockQuantity,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task UpdateProduct_WithInvalidRequest_ReturnsBadRequestAndDoesNotPersistChanges()
    {
        // Arrange
        var product = new Product(
            $"Product With Invalid Update {Guid.NewGuid()}",
            25.99m,
            10);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Products.Add(product);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{product.Id}",
            adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "",
            Price = -10m,
            StockQuantity = -5
        });

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.BadRequest,
            httpResponse.StatusCode);

        // Assert: original data remains unchanged
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedProduct =
            await assertDbContext.Products
                .AsNoTracking()
                .SingleAsync(
                    existingProduct =>
                        existingProduct.Id == product.Id);

        Assert.Equal(product.Name, persistedProduct.Name);
        Assert.Equal(product.Price, persistedProduct.Price);

        Assert.Equal(
            product.StockQuantity,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task UpdateProduct_WithNonExistingProduct_ReturnsNotFound()
    {
        // Arrange
        var missingProductId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{missingProductId}",
            adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Missing Product",
            Price = 49.99m,
            StockQuantity = 10
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var productId = Guid.NewGuid();

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/products/{productId}");

        request.Content = JsonContent.Create(new
        {
            Name = "Unauthorized Update",
            Price = 49.99m,
            StockQuantity = 10
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var productId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{productId}",
            customerToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Forbidden Update",
            Price = 49.99m,
            StockQuantity = 10
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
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