using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Authentication;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Customers;
using OrderManagement.Domain.Customers;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Customers;

public sealed class GetAllCustomersTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetAllCustomersTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllCustomers_WithValidPagination_ReturnsRequestedPage()
    {
        // Arrange
        var uniqueSearchTerm =
            $"pagination-{Guid.NewGuid()}";

        var firstCustomer = new Customer(
            $"{uniqueSearchTerm} First",
            $"first-{Guid.NewGuid()}@example.com");

        var secondCustomer = new Customer(
            $"{uniqueSearchTerm} Second",
            $"second-{Guid.NewGuid()}@example.com");

        var thirdCustomer = new Customer(
            $"{uniqueSearchTerm} Third",
            $"third-{Guid.NewGuid()}@example.com");

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.AddRange(
                firstCustomer,
                secondCustomer,
                thirdCustomer);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        var encodedSearchTerm =
            Uri.EscapeDataString(uniqueSearchTerm);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/customers" +
            $"?pageNumber=1&pageSize=2&search={encodedSearchTerm}",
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
                    PagedResponse<CustomerResponse>>();

        Assert.NotNull(response);

        Assert.Equal(1, response.PageNumber);
        Assert.Equal(2, response.PageSize);
        Assert.Equal(3, response.TotalCount);
        Assert.Equal(2, response.Items.Count);
        Assert.Equal(2, response.TotalPages);
        Assert.False(response.HasPreviousPage);
        Assert.True(response.HasNextPage);

        Assert.All(
            response.Items,
            customer => Assert.Contains(
                uniqueSearchTerm,
                customer.Name,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetAllCustomers_WithSearch_ReturnsOnlyMatchingCustomers()
    {
        // Arrange
        var uniqueSearchTerm =
            $"search-{Guid.NewGuid()}";

        var matchingByName = new Customer(
            $"{uniqueSearchTerm} Customer",
            $"name-match-{Guid.NewGuid()}@example.com");

        var matchingByEmail = new Customer(
            "Different Customer Name",
            $"{uniqueSearchTerm}-{Guid.NewGuid()}@example.com");

        var nonMatchingCustomer = new Customer(
            $"unrelated-{Guid.NewGuid()}",
            $"unrelated-{Guid.NewGuid()}@example.com");

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Customers.AddRange(
                matchingByName,
                matchingByEmail,
                nonMatchingCustomer);

            await seedDbContext.SaveChangesAsync();
        }

        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        var encodedSearchTerm =
            Uri.EscapeDataString(uniqueSearchTerm);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/customers" +
            $"?pageNumber=1&pageSize=10&search={encodedSearchTerm}",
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
                    PagedResponse<CustomerResponse>>();

        Assert.NotNull(response);
        Assert.Equal(2, response.TotalCount);
        Assert.Equal(2, response.Items.Count);

        Assert.Contains(
            response.Items,
            customer =>
                customer.Id == matchingByName.Id);

        Assert.Contains(
            response.Items,
            customer =>
                customer.Id == matchingByEmail.Id);

        Assert.DoesNotContain(
            response.Items,
            customer =>
                customer.Id == nonMatchingCustomer.Id);
    }

    [Fact]
    public async Task GetAllCustomers_WithInvalidPagination_ClampsValues()
    {
        // Arrange
        var adminToken = CreateToken(
            "integration-test-admin",
            "Admin");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/customers?pageNumber=0&pageSize=500",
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
                    PagedResponse<CustomerResponse>>();

        Assert.NotNull(response);
        Assert.Equal(1, response.PageNumber);
        Assert.Equal(100, response.PageSize);
    }

    [Fact]
    public async Task GetAllCustomers_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/customers?pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAllCustomers_WithCustomerRole_ReturnsForbidden()
    {
        // Arrange
        var customerToken = CreateToken(
            "integration-test-customer",
            "Customer");

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/customers?pageNumber=1&pageSize=10",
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