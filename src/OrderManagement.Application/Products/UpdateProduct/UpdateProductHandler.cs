using OrderManagement.Application.Products.CreateProduct;

namespace OrderManagement.Application.Products.UpdateProduct;

public sealed class UpdateProductHandler
{
    private readonly IProductRepository _productRepository;

    public UpdateProductHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse> HandleAsync(
        UpdateProductCommand command, 
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetProductForUpdateAsync(
            command.Id,
            cancellationToken);
        
        if(product is null)
        {
            throw new ProductNotFoundException(command.Id);
        }

        product.Update(
            command.Name,
            command.Price,
            command.StockQuantity);

        await _productRepository.SaveChangesAsync(cancellationToken);

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity);

    }
    

}
