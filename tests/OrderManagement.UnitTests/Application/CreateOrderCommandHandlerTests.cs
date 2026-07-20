using NSubstitute;
using OrderManagement.Application.Common.Interfaces;
using OrderManagement.Application.Orders.Commands.CreateOrder;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.UnitTests.Application;

public class CreateOrderCommandHandlerTests
{
    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CreateOrderCommandHandler CreateSut() => new(_repository, _unitOfWork);

    [Fact]
    public async Task Handle_ValidCommand_PersistsOrderAndReturnsDtoWithDomainTotal()
    {
        var command = new CreateOrderCommand(Guid.NewGuid(), new[]
        {
            new CreateOrderItem("Keyboard", 2, 100m),
            new CreateOrderItem("Mouse", 1, 50m)
        });

        var result = await CreateSut().Handle(command, CancellationToken.None);

        Assert.Equal(command.CustomerId, result.CustomerId);
        Assert.Equal("Pending", result.Status);
        Assert.Equal(250m, result.TotalAmount); // 2*100 + 1*50, computed by the domain
        Assert.Equal(2, result.Items.Count);

        await _repository.Received(1).AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidItem_PropagatesDomainExceptionAndDoesNotPersist()
    {
        var command = new CreateOrderCommand(Guid.NewGuid(), new[]
        {
            new CreateOrderItem("Broken", 0, 10m) // quantity must be > 0
        });

        await Assert.ThrowsAsync<DomainException>(() => CreateSut().Handle(command, CancellationToken.None));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
