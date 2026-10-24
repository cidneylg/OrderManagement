namespace OrderManagement.Application.Products.DeleteProduct;

public sealed class DeleteProductHandler
{
    private readonly IProductRepository _productRespository;

    public DeleteProductHandler(IProductRepository productRepository)
    {
        _productRespository = productRepository;
    }

    public async Task HandleAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRespository.GetProductForUpdateAsync(
            id,
            cancellationToken);
        
        if(product is null)
        {
            throw new ProductNotFoundException(id);
        }
        
        _productRespository.DeleteProduct(product);

        await _productRespository.SaveChangesAsync(cancellationToken);

        return;
        
    }
}
