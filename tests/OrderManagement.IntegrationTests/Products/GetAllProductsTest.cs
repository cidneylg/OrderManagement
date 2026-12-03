using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Products;
using OrderManagement.Domain.Products;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.IntegrationTests.Products;

public sealed class GetAllProductsTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetAllProductsTest(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllProducts_WithValidPagination_ReturnsRequestedPage()
    {
        // Arrange
        var uniqueSearchTerm =
            $"pagination-{Guid.NewGuid()}";

        var firstProduct = new Product(
            $"{uniqueSearchTerm} Keyboard",
            50m,
            10);

        var secondProduct = new Product(
            $"{uniqueSearchTerm} Mouse",
            25m,
            20);

        var thirdProduct = new Product(
            $"{uniqueSearchTerm} Monitor",
            200m,
            5);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Products.AddRange(
                firstProduct,
                secondProduct,
                thirdProduct);

            await seedDbContext.SaveChangesAsync();
        }

        var encodedSearchTerm =
            Uri.EscapeDataString(uniqueSearchTerm);

        // Act
        var httpResponse = await _client.GetAsync(
            "/api/products" +
            $"?pageNumber=1&pageSize=2&search={encodedSearchTerm}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<
                    PagedResponse<ProductResponse>>();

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
            product => Assert.Contains(
                uniqueSearchTerm,
                product.Name,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetAllProducts_WithSearch_ReturnsOnlyMatchingProducts()
    {
        // Arrange
        var uniqueSearchTerm =
            $"search-{Guid.NewGuid()}";

        var firstMatchingProduct = new Product(
            $"{uniqueSearchTerm} Keyboard",
            50m,
            10);

        var secondMatchingProduct = new Product(
            $"{uniqueSearchTerm} Mouse",
            25m,
            20);

        var nonMatchingProduct = new Product(
            $"Unrelated Product {Guid.NewGuid()}",
            200m,
            5);

        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDbContext =
                seedScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            seedDbContext.Products.AddRange(
                firstMatchingProduct,
                secondMatchingProduct,
                nonMatchingProduct);

            await seedDbContext.SaveChangesAsync();
        }

        var encodedSearchTerm =
            Uri.EscapeDataString(uniqueSearchTerm);

        // Act
        var httpResponse = await _client.GetAsync(
            "/api/products" +
            $"?pageNumber=1&pageSize=10&search={encodedSearchTerm}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<
                    PagedResponse<ProductResponse>>();

        Assert.NotNull(response);
        Assert.Equal(2, response.TotalCount);
        Assert.Equal(2, response.Items.Count);

        Assert.Contains(
            response.Items,
            product =>
                product.Id == firstMatchingProduct.Id);

        Assert.Contains(
            response.Items,
            product =>
                product.Id == secondMatchingProduct.Id);

        Assert.DoesNotContain(
            response.Items,
            product =>
                product.Id == nonMatchingProduct.Id);
    }

    [Fact]
    public async Task GetAllProducts_WithInvalidPagination_ClampsValues()
    {
        // Act
        var httpResponse = await _client.GetAsync(
            "/api/products?pageNumber=0&pageSize=500");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            httpResponse.StatusCode);

        var response =
            await httpResponse.Content
                .ReadFromJsonAsync<
                    PagedResponse<ProductResponse>>();

        Assert.NotNull(response);
        Assert.Equal(1, response.PageNumber);
        Assert.Equal(100, response.PageSize);
    }

    [Fact]
    public async Task GetAllProducts_WithoutAuthentication_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/products?pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}