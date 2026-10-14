using OrderManagement.Domain.Products;

namespace OrderManagement.Application.Products.CreateProduct;

public sealed class CreateProductHandler
{
    private readonly IProductRepository _productRepository;
    public CreateProductHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse> HandleAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        
        var product = new Product(
            command.Name,
            command.Price,
            command.StockQuantity);
        
        await _productRepository.AddProductAsync(
            product,
            cancellationToken);

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity);

    }

}
