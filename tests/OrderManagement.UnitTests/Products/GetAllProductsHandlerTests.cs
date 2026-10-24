using OrderManagement.Application.Products;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Domain.Products;
using OrderManagement.UnitTest.Mocks;

namespace OrderManagement.UnitTest.Products;

public sealed class GetAllProductsHandlerTests
{
    [Fact]
    public async Task Handle_WhenProductsExist_ReturnsAllProducts()
    {
        // Arrange
        var repository = new MockProductRepository();

        var firstProduct = new Product(
            "Mechanical Keyboard",
            89.99m,
            25);

        var secondProduct = new Product(
            "Wireless Mouse",
            39.99m,
            40);

        await repository.AddProductAsync(firstProduct);
        await repository.AddProductAsync(secondProduct);

        var handler = new GetAllProductsHandler(repository);

        var query = new GetProductsQuery(
                    PageNumber: 1,
                    PageSize: 10,
                    Search: null);


        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Equal(2, response.Items.Count);

        Assert.Contains(
            response.Items,
            product => product.Id == firstProduct.Id);

        Assert.Contains(
            response.Items,
            product => product.Id == secondProduct.Id);
    }

    [Fact]
    public async Task Handle_WhenProductsExist_ReturnsOnlyTheRequestedPage()
    {
        // Arrange
        var repository = new MockProductRepository();

        var productsToAdd = BuildProductList();

        foreach(Product product in productsToAdd){
            await repository.AddProductAsync(product);
        }

        var handler = new GetAllProductsHandler(repository);

        var query = new GetProductsQuery(
                    PageNumber: 2,
                    PageSize: 2,
                    Search: null);


        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Equal(2, response.Items.Count);
        Assert.Equal(8, response.TotalCount);
        Assert.Equal(4, response.TotalPages);

    }

    [Fact]
    public async Task Handle_WhenProductsExist_ReturnsThefilteredTotalCount()
    {
        // Arrange
        var repository = new MockProductRepository();

        var productsToAdd = BuildProductList();

        foreach(Product product in productsToAdd){
            await repository.AddProductAsync(product);
        }

        var handler = new GetAllProductsHandler(repository);

        var query = new GetProductsQuery(
                    PageNumber: 1,
                    PageSize: 2,
                    Search: "Mouse");


        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Equal(3, response.TotalCount);

    }

    [Fact]
    public async Task Handle_WhenProductsExist_FiltersProductsByName()
    {
        // Arrange
        var repository = new MockProductRepository();

        var productsToAdd = BuildProductList();

        foreach(Product product in productsToAdd){
            await repository.AddProductAsync(product);
        }

        var handler = new GetAllProductsHandler(repository);

        var query = new GetProductsQuery(
                    PageNumber: 1,
                    PageSize: 8,
                    Search: "Mouse");


        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Contains(response.Items, product => product.Name.Contains("Mouse"));
    }

    [Fact]
    public async Task Handle_WhenNoProductsExist_ReturnsEmptyList()
    {
        // Arrange
        var repository = new MockProductRepository();
        var handler = new GetAllProductsHandler(repository);

        var query = new GetProductsQuery(
            PageNumber: 1,
            PageSize: 10,
            Search: null);

        // Act
        var response = await handler.HandleAsync(query);

        // Assert
        Assert.Empty(response.Items);
    }

    private List<Product> BuildProductList()
    {
        List<Product> productsToAdd = [];

        productsToAdd.Add(new Product(
            "Mechanical Keyboard",
            89.99m,
            25));

        productsToAdd.Add(new Product(
            "Desktop",
            39.99m,
            40));

        productsToAdd.Add(new Product(
            "Touch Screen",
            39.99m,
            40));

        productsToAdd.Add(new Product(
            "Executive Chair",
            39.99m,
            40));

        productsToAdd.Add(new Product(
            "Wireless WebCam",
            39.99m,
            40));
        
        productsToAdd.Add(new Product(
            "Wireless Mouse",
            39.99m,
            40));

        productsToAdd.Add(new Product(
            "Wireless Mouse",
            39.99m,
            40));

        productsToAdd.Add(new Product(
            "Wireless Mouse",
            39.99m,
            40));

        return productsToAdd;
    }
}
