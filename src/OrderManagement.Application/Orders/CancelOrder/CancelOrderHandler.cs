using OrderManagement.Application.Common;
using OrderManagement.Application.Products;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Products;
using Microsoft.Extensions.Logging;

namespace OrderManagement.Application.Orders.CancelOrder;

public sealed class CancelOrderHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCache _productCache;
    private readonly ILogger<CancelOrderHandler> _logger;

    public CancelOrderHandler(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        IProductCache productCache,
        ILogger<CancelOrderHandler> logger)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _productCache = productCache;
        _logger = logger;
    }

    public async Task<OrderResponse> HandleAsync(
        CancelOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetOrderForUpdateAsync(
            command.OrderId,
            cancellationToken);

        if (order is null)
        {
            throw new OrderNotFoundException(command.OrderId);
        }

        if (order.Status == OrderStatus.CANCELLED)
        {
            return MapResponse(order);
        }

        var productsToRestore =
            new List<(Product Product, int Quantity)>();

        foreach (var item in order.Items)
        {
            var product =
                await _productRepository.GetProductForUpdateAsync(
                    item.ProductId,
                    cancellationToken);

            if (product is null)
            {
                throw new InvalidOperationException(
                    $"Product '{item.ProductId}' was not found.");
            }

            productsToRestore.Add((product, item.Quantity));
        }

        bool statusChanged;

        try
        {
            statusChanged = order.Cancel();
        }
        catch(InvalidOperationException)
        {
            throw new InvalidOrderStatusTransitionException(
                order.Id,
                order.Status,
                OrderStatus.CANCELLED);
        }

        if (!statusChanged)
        {
            return MapResponse(order);
        }

        foreach (var entry in productsToRestore)
        {
            entry.Product.IncreaseStock(entry.Quantity);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var affectedProductIds = productsToRestore
            .Select(entry => entry.Product.Id)
            .Distinct();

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

        return MapResponse(order);
    }

    private static OrderResponse MapResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAtUtc,
            order.Total);
    }
}