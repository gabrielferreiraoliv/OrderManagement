using OrderManagement.Domain.Enums;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Domain.Entities;

public class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // Computed from the items, never stored, so it can't drift.
    public decimal TotalAmount => _items.Sum(item => item.LineTotal);

    // EF needs a parameterless ctor.
    private Order()
    {
    }

    public static Order Create(Guid customerId, IEnumerable<OrderItem> items)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CustomerId is required.");

        var itemList = items?.ToList() ?? new List<OrderItem>();
        if (itemList.Count == 0)
            throw new DomainException("An order must contain at least one item.");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var item in itemList)
            order.AddItem(item);

        return order;
    }

    private void AddItem(OrderItem item)
    {
        item.AssignToOrder(Id);
        _items.Add(item);
    }

    public void Cancel()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException(
                $"Only orders with status '{OrderStatus.Pending}' can be cancelled. Current status: '{Status}'.");

        Status = OrderStatus.Cancelled;
    }
}
