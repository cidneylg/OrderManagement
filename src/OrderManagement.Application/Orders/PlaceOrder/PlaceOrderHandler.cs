using OrderManagement.Application.Customers;
using OrderManagement.Application.Products;
using OrderManagement.Domain.Orders;
using OrderManagement.Application.Common;
using Microsoft.Extensions.Logging;

namespace OrderManagement.Application.Orders.PlaceOrder;

public sealed class PlaceOrderHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IProductCache _productCache;
    private readonly ILogger<PlaceOrderHandler> _logger;


    public PlaceOrderHandler(
        IUnitOfWork unitOfWork,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        IProductCache productCache,
        ILogger<PlaceOrderHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _productCache = productCache;
        _logger = logger;
    }

    public async Task<OrderResponse> HandleAsync(
        PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(
            command.CustomerId,
            cancellationToken);
        
        if(customer is null)
        {
            throw new CustomerNotFoundException(
                command.CustomerId);
        }

        var order = new Order(command.CustomerId);

        HashSet<Guid> affectedProductIds = [];

        foreach(var requestedItem in command.Items)
        {
            var product = await _productRepository.GetProductForUpdateAsync(
                requestedItem.ProductId,
                cancellationToken);
            
            if(product is null)
            {
                throw new ProductNotFoundException(
                    requestedItem.ProductId);
            }

            if(requestedItem.Quantity > product.StockQuantity)
            {
                throw new InsufficientStockException(
                    product.Id,
                    requestedItem.Quantity,
                    product.StockQuantity);
            }

            order.AddItem(
                product.Id,
                product.Name,
                product.Price,
                requestedItem.Quantity);

            product.DecreaseStock(requestedItem.Quantity);
            
            affectedProductIds.Add(product.Id);
        }

        order.Complete();
        
        await _orderRepository.AddOrderAsync(
            order,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach(var productId in affectedProductIds)
        {
            try
            {
                await _productCache.RemoveCachedProductByIdAsync(
                    productId,
                    cancellationToken);
            }
            catch(Exception ex) when(
                ex is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    ex,
                    "Product cache removal failed for product {ProductId}.",
                    productId);
            }
        }

        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAtUtc,
            order.Total);
        
    }
}
