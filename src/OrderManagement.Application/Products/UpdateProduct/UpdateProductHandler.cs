using OrderManagement.Application.Products.CreateProduct;
using Microsoft.Extensions.Logging;

namespace OrderManagement.Application.Products.UpdateProduct;

public sealed class UpdateProductHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IProductCache _productCache;
    private readonly ILogger<UpdateProductHandler> _logger;

    public UpdateProductHandler(
        IProductRepository productRepository,
        IProductCache productCache,
        ILogger<UpdateProductHandler> logger)
    {
        _productRepository = productRepository;
        _productCache = productCache;
        _logger = logger;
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

        try
        {
            await _productCache.RemoveCachedProductByIdAsync(
                product.Id,
                cancellationToken);
        }
        catch(Exception ex) when (
            ex is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Product cache removal failed for product {ProductId}.",
                product.Id
            );
        }

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity);

    }
    

}
