using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Products;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Products;

public sealed class CreateProductTest : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public CreateProductTest(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateProduct_WithValidRequest_ReturnsCreatedAndPersistsProduct()
    {
        // Arrange
        var productName =
            $"Integration Test Product {Guid.NewGuid()}";

        const decimal price = 49.99m;
        const int stockQuantity = 10;

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = productName,
            Price = price,
            StockQuantity = stockQuantity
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
                .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(response);
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(productName, response.Name);
        Assert.Equal(price, response.Price);
        Assert.Equal(stockQuantity, response.StockQuantity);

        Assert.EndsWith(
            $"/api/products/{response.Id}",
            httpResponse.Headers.Location.ToString(),
            StringComparison.OrdinalIgnoreCase);

        // Assert: persisted database state
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedProduct =
            await assertDbContext.Products
                .AsNoTracking()
                .SingleAsync(
                    product => product.Id == response.Id);

        Assert.Equal(productName, persistedProduct.Name);
        Assert.Equal(price, persistedProduct.Price);

        Assert.Equal(
            stockQuantity,
            persistedProduct.StockQuantity);
    }

    [Fact]
    public async Task GetProduct_WithExistingProduct_ReturnsCreatedProduct()
    {
        // Arrange
        var productName =
            $"Product To Retrieve {Guid.NewGuid()}";

        const decimal price = 25.99m;
        const int stockQuantity = 5;

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var createRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        createRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        createRequest.Content = JsonContent.Create(new
        {
            Name = productName,
            Price = price,
            StockQuantity = stockQuantity
        });

        var createResponse =
            await _client.SendAsync(createRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        Assert.NotNull(createResponse.Headers.Location);

        var createdProduct =
            await createResponse.Content
                .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(createdProduct);

        // Act
        var httpResponse =
            await _client.GetAsync(
                createResponse.Headers.Location);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var retrievedProduct =
            await httpResponse.Content
                .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(retrievedProduct);

        Assert.Equal(
            createdProduct.Id,
            retrievedProduct.Id);

        Assert.Equal(
            productName,
            retrievedProduct.Name);

        Assert.Equal(
            price,
            retrievedProduct.Price);

        Assert.Equal(
            stockQuantity,
            retrievedProduct.StockQuantity);
    }

    [Fact]
    public async Task GetProduct_WithNonExistingProduct_ReturnsNotFound()
    {
        // Arrange
        var productId = Guid.NewGuid();

        // Act
        var response =
            await _client.GetAsync($"/api/products/{productId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var tokenService =
            scope.ServiceProvider.GetRequiredService<JwtTokenService>();

        var adminToken = tokenService.CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "",
            Price = -10m,
            StockQuantity = -5
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        request.Content = JsonContent.Create(new
        {
            Name = "Unauthorized Product",
            Price = 25.99m,
            StockQuantity = 5
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var tokenService =
            scope.ServiceProvider.GetRequiredService<JwtTokenService>();

        var customerToken = tokenService.CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                customerToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Forbidden Product",
            Price = 25.99m,
            StockQuantity = 5
        });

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
