namespace OrderManagement.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal Total => _items.Sum(item => item.LineTotal);

    public Order(Guid customerId)
    {
        if(customerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Customer ID cannot be empty.",
                nameof(customerId));
        }

        Id = Guid.NewGuid();
        CustomerId = customerId;
        Status = OrderStatus.PENDING;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void AddItem(
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity)
    {
        var item = new OrderItem(
            productId,
            productName,
            unitPrice,
            quantity);
        
        _items.Add(item);
    }

    public void Complete()
    {
        if(_items.Count == 0)
        {
            throw new InvalidOperationException(
                "An order must contain at least one item.");
        }

        Status = OrderStatus.COMPLETED;
    }

    public bool Cancel()
    {
        if (Status == OrderStatus.CANCELLED)
        {
            return false;
        }

        if (Status != OrderStatus.COMPLETED)
        {
            throw new InvalidOperationException(
                $"An order with status '{Status}' cannot be cancelled.");
        }

        Status = OrderStatus.CANCELLED;

        return true;
    }
}
