using OrderManagement.Application.Products.CreateProduct;

namespace OrderManagement.Application.Products.GetProduct;

public sealed class GetAllProductsHandler
{
    private readonly IProductRepository _productRepository;

    public GetAllProductsHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }
    public async Task<IReadOnlyList<ProductResponse>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllProductsAsync(cancellationToken);
        
        return products.Select(product => new ProductResponse(
                                    product.Id,
                                    product.Name,
                                    product.Price,
                                    product.StockQuantity))
                                .ToList();
    }
}
