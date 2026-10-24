using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Domain.Products;

namespace OrderManagement.Application.Products.GetProduct;

public sealed class GetAllProductsHandler
{
    private readonly IProductRepository _productRepository;

    public GetAllProductsHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }
    public async Task<PagedResponse<ProductResponse>> HandleAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _productRepository.GetAllProductsPagedAsync(
            query.PageNumber,
            query.PageSize,
            query.Search,
            cancellationToken);
        
        var items = result.Products.Select(product => new ProductResponse(
                                                            product.Id,
                                                            product.Name,
                                                            product.Price,
                                                            product.StockQuantity))
                                                        .ToList();
        
        return new PagedResponse<ProductResponse>(
            items,
            query.PageNumber,
            query.PageSize,
            result.TotalCount);
    }
}
