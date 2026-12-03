using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Domain.Products;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Products;

public sealed class DeleteProductTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DeleteProductTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task DeleteProduct_WithExistingProduct_ReturnsNoContentAndRemovesProduct()
    {
        // Arrange
        var product = new Product(
            $"Product To Delete {Guid.NewGuid()}",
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
            HttpMethod.Delete,
            $"/api/products/{product.Id}",
            adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert: HTTP response
        Assert.Equal(
            HttpStatusCode.NoContent,
            httpResponse.StatusCode);

        Assert.Equal(
            0,
            httpResponse.Content.Headers.ContentLength ?? 0);

        // Assert: persisted database state
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var productExists =
            await assertDbContext.Products
                .AsNoTracking()
                .AnyAsync(
                    existingProduct =>
                        existingProduct.Id == product.Id);

        Assert.False(productExists);
    }

    [Fact]
    public async Task DeleteProduct_WithNonExistingProduct_ReturnsNotFound()
    {
        // Arrange
        var missingProductId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Delete,
            $"/api/products/{missingProductId}",
            adminToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var productId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync(
            $"/api/products/{productId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var productId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Delete,
            $"/api/products/{productId}",
            customerToken);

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