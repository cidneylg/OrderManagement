using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Customers;
using OrderManagement.Domain.Customers;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Customers;

public sealed class GetCustomerByIdTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetCustomerByIdTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCustomerById_WithExistingCustomer_ReturnsCustomer()
    {
        // Arrange
        var customer = new Customer(
            "Customer To Retrieve",
            $"retrieve-{Guid.NewGuid()}@example.com");

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.Add(customer);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            $"/api/customers/{customer.Id}",
            adminToken);

        // Act
        var httpResponse = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(response);
        Assert.Equal(customer.Id, response.Id);
        Assert.Equal(customer.Name, response.Name);
        Assert.Equal(customer.Email, response.Email);
    }

    [Fact]
    public async Task GetCustomerById_WithNonExistingCustomer_ReturnsNotFound()
    {
        // Arrange
        var missingCustomerId = Guid.NewGuid();

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            $"/api/customers/{missingCustomerId}",
            adminToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCustomerById_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/customers/{customerId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCustomerById_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            $"/api/customers/{customerId}",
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