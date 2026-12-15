using Microsoft.Extensions.Logging;

namespace OrderManagement.Application.Products.GetProduct;

public sealed class GetProductByIdHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IProductCache _productCache;
    private readonly ILogger<GetProductByIdHandler> _logger;

    public GetProductByIdHandler(
        IProductRepository productRepository,
        IProductCache productCache,
        ILogger<GetProductByIdHandler> logger)
    {
        _productRepository = productRepository;
        _productCache = productCache;
        _logger = logger;
    }

    public async Task<ProductResponse?> HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ProductResponse? cachedProduct;

        try
        {
            cachedProduct =
                await _productCache
                    .GetCachedProductByIdAsync(id, cancellationToken);
        }
        catch (Exception ex) when (
            ex is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Product cache read failed for product {ProductId}. "
                + "Falling back to the database.",
                id);
            cachedProduct = null;
        }

        if (cachedProduct is not null)
        {
            return cachedProduct;
        }

        var product =
            await _productRepository
                .GetProductByIdAsync(id, cancellationToken);

        if (product is null)
        {
            throw new ProductNotFoundException(id);
        }

        var productResponse = new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity);

        try
        {
            await _productCache.CacheProductAsync(
                productResponse,
                TimeSpan.FromMinutes(1),
                cancellationToken);
        }
        catch(Exception ex) when (
            ex is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Product cache write failed for {ProductId}.",
                id);
        }

        return productResponse;
    }
}
