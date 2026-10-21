namespace OrderManagement.Application.Products.DeleteProduct;

public sealed class DeleteProductHandler
{
    private readonly IProductRepository _productRespository;

    public DeleteProductHandler(IProductRepository productRepository)
    {
        _productRespository = productRepository;
    }

    public async Task<bool> HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRespository.GetProductForUpdateAsync(
            id,
            cancellationToken);
        
        if(product is null)
        {
            return false;
        }
        
        _productRespository.DeleteProduct(product);

        await _productRespository.SaveChangesAsync(cancellationToken);

        return true;
        
    }
}
