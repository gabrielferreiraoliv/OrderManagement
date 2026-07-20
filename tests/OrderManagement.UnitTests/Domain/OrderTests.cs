using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.UnitTests.Domain;

public class OrderTests
{
    private static OrderItem Item(int qty = 1, decimal price = 10m, string name = "Widget")
        => new(name, qty, price);

    [Fact]
    public void Create_WithValidItems_ProducesPendingOrder()
    {
        var order = Order.Create(Guid.NewGuid(), new[] { Item() });

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Single(order.Items);
        Assert.NotEqual(Guid.Empty, order.Id);
    }

    [Fact]
    public void Create_WithoutItems_Throws()
    {
        var ex = Assert.Throws<DomainException>(() => Order.Create(Guid.NewGuid(), Array.Empty<OrderItem>()));
        Assert.Contains("at least one item", ex.Message);
    }

    [Fact]
    public void Create_WithEmptyCustomerId_Throws()
    {
        Assert.Throws<DomainException>(() => Order.Create(Guid.Empty, new[] { Item() }));
    }

    [Fact]
    public void TotalAmount_IsSumOfLineTotals_CalculatedInDomain()
    {
        var order = Order.Create(Guid.NewGuid(), new[]
        {
            Item(qty: 2, price: 10.50m), // 21.00
            Item(qty: 3, price: 4.00m)   // 12.00
        });

        Assert.Equal(33.00m, order.TotalAmount);
    }

    [Fact]
    public void Cancel_WhenPending_SetsStatusToCancelled()
    {
        var order = Order.Create(Guid.NewGuid(), new[] { Item() });

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_Throws()
    {
        var order = Order.Create(Guid.NewGuid(), new[] { Item() });
        order.Cancel();

        var ex = Assert.Throws<DomainException>(() => order.Cancel());
        Assert.Contains("can be cancelled", ex.Message);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    public void OrderItem_WithNonPositiveQuantityOrPrice_Throws(int quantity, decimal unitPrice)
    {
        Assert.Throws<DomainException>(() => new OrderItem("Widget", quantity, unitPrice));
    }

    [Fact]
    public void OrderItem_LineTotal_IsQuantityTimesUnitPrice()
    {
        var item = new OrderItem("Widget", 4, 2.5m);
        Assert.Equal(10m, item.LineTotal);
    }
}
