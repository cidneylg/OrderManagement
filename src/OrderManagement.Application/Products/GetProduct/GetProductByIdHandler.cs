using OrderManagement.Application.Products.CreateProduct;

namespace OrderManagement.Application.Products.GetProduct;

public sealed class GetProductByIdHandler
{
    private readonly IProductRepository _productRepository;

    public GetProductByIdHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse?> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetProductByIdAsync(id,cancellationToken);

        if(product is null)
        {
            throw new ProductNotFoundException(id);
        }

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity );
    }
}
