using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Customers;
using OrderManagement.Infrastructure.Persistence;
using Xunit;

namespace OrderManagement.IntegrationTests.Customers;

public sealed class CreateCustomerTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CreateCustomerTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateCustomer_WithValidRequest_ReturnsCreatedAndPersistsCustomer()
    {
        // Arrange
        var email =
            $"created-customer-{Guid.NewGuid()}@example.com";

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customers");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Created Customer",
            Email = email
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
                .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(response);
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Created Customer", response.Name);
        Assert.Equal(email, response.Email);

        Assert.EndsWith(
            $"/api/customers/{response.Id}",
            httpResponse.Headers.Location.ToString(),
            StringComparison.OrdinalIgnoreCase);

        // Assert: persisted database state
        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext =
            assertScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var persistedCustomer =
            await assertDbContext.Customers
                .AsNoTracking()
                .SingleAsync(
                    customer =>
                        customer.Id == response.Id);

        Assert.Equal(
            "Created Customer",
            persistedCustomer.Name);

        Assert.Equal(
            email,
            persistedCustomer.Email);
    }

    [Fact]
    public async Task CreateCustomer_WithInvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customers");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                adminToken);

        request.Content = JsonContent.Create(new
        {
            Name = "",
            Email = "not-an-email"
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateCustomer_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customers");

        request.Content = JsonContent.Create(new
        {
            Name = "Unauthorized Customer",
            Email =
                $"unauthorized-{Guid.NewGuid()}@example.com"
        });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateCustomer_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customers");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                customerToken);

        request.Content = JsonContent.Create(new
        {
            Name = "Forbidden Customer",
            Email =
                $"forbidden-{Guid.NewGuid()}@example.com"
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