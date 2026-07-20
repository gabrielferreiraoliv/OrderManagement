using NSubstitute;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Common.Interfaces;
using OrderManagement.Application.Orders.Queries.GetOrderById;
using OrderManagement.Application.Orders.Queries.GetOrders;
using OrderManagement.Domain.Entities;

namespace OrderManagement.UnitTests.Application;

public class OrderQueryHandlersTests
{
    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();

    private static Order SampleOrder()
        => Order.Create(Guid.NewGuid(), new[] { new OrderItem("Widget", 2, 25m) });

    [Fact]
    public async Task GetOrders_MapsRepositoryPageIntoPagedResult()
    {
        var orders = new[] { SampleOrder(), SampleOrder() };
        _repository.GetPagedAsync(1, 10, Arg.Any<CancellationToken>())
            .Returns((orders, 42));

        var handler = new GetOrdersQueryHandler(_repository);

        var result = await handler.Handle(new GetOrdersQuery(1, 10), CancellationToken.None);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(42, result.TotalCount);
        Assert.Equal(5, result.TotalPages);
        Assert.Equal(50m, result.Items[0].TotalAmount); // 2 * 25
    }

    [Fact]
    public async Task GetOrderById_ExistingOrder_ReturnsDto()
    {
        var order = SampleOrder();
        _repository.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);

        var handler = new GetOrderByIdQueryHandler(_repository);

        var result = await handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

        Assert.Equal(order.Id, result.Id);
        Assert.Equal(50m, result.TotalAmount);
    }

    [Fact]
    public async Task GetOrderById_MissingOrder_ThrowsNotFound()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Order?)null);

        var handler = new GetOrderByIdQueryHandler(_repository);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetOrderByIdQuery(Guid.NewGuid()), CancellationToken.None));
    }
}
