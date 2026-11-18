using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using Xunit;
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
    public async Task CreateProduct_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var JwtTokenService = scope.ServiceProvider.GetRequiredService<JwtTokenService>();

        var adminToken = JwtTokenService.CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/products");

        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Integration Test Product",
            Price = 49.99m,
            StockQuantity = 10
        });

        // Act
        var response = await _client.SendAsync(request);

        Console.WriteLine($"Status: {response.StatusCode}");

        foreach(var header in response.Headers)
        {
            Console.WriteLine($"{header.Key}: {string.Join(", ", header.Value)}");
        }

        var body = await response.Content.ReadAsStringAsync();

        Console.WriteLine($"Body: {body}");

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

    }

    [Fact]
    public async Task GetProduct_WithExistingProduct_ReturnsOk()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        var tokenService =
            scope.ServiceProvider.GetRequiredService<JwtTokenService>();

        var adminToken = tokenService.CreateToken(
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
            Name = "Product To Retrieve",
            Price = 25.99m,
            StockQuantity = 5
        });

        var createResponse =
            await _client.SendAsync(createRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        Assert.NotNull(createResponse.Headers.Location);

        // Act
        var response =
            await _client.GetAsync(createResponse.Headers.Location);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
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

}
