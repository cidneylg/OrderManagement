using Microsoft.Extensions.Logging;

namespace OrderManagement.Application.Products.DeleteProduct;

public sealed class DeleteProductHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IProductCache _productCache;
    private readonly ILogger<DeleteProductHandler> _logger;

    public DeleteProductHandler(
        IProductRepository productRepository,
        IProductCache productCache,
        ILogger<DeleteProductHandler> logger)
    {
        _productRepository = productRepository;
        _productCache = productCache;
        _logger = logger;
    }

    public async Task HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetProductForUpdateAsync(
            id,
            cancellationToken);
        
        if(product is null)
        {
            throw new ProductNotFoundException(id);
        }
        
        _productRepository.DeleteProduct(product);

        await _productRepository.SaveChangesAsync(cancellationToken);

        try
        {
            await _productCache.RemoveCachedProductByIdAsync(
                product.Id,
                cancellationToken);
        }
        catch(Exception ex) when(
            ex is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Product cache removal failed for {ProductId}.",
                product.Id);
        }
    }
}
