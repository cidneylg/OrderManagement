using OrderManagement.Application.Customers;
using OrderManagement.Application.Products;
using OrderManagement.Domain.Orders;
using OrderManagement.Application.Common;

namespace OrderManagement.Application.Orders.PlaceOrder;

public sealed class PlaceOrderHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;

    public PlaceOrderHandler(
        IUnitOfWork unitOfWork,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IOrderRepository orderRepository)
    {
        _unitOfWork = unitOfWork;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _orderRepository = orderRepository;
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
            throw new InvalidOperationException(
                $"Customer '{command.CustomerId}' was not found.");            
        }

        var order = new Order(command.CustomerId);

        foreach(var requestedItem in command.Items)
        {
            var product = await _productRepository.GetProductForUpdateAsync(
                requestedItem.ProductId,
                cancellationToken);
            
            if(product is null)
            {
                throw new InvalidOperationException(
                    $"Product '{requestedItem.ProductId}' was not found."); 
            }

            if(requestedItem.Quantity > product.StockQuantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{product.Id}'.");
            }

            order.AddItem(
                product.Id,
                product.Name,
                product.Price,
                requestedItem.Quantity);

            product.DecreaseStock(requestedItem.Quantity);
            

        }

        order.Complete();
        
        await _orderRepository.AddOrderAsync(
            order,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAtUtc,
            order.Total);
        
    }
}
