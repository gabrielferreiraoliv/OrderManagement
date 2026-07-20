using MediatR;
using OrderManagement.Application.Orders.Dtos;

namespace OrderManagement.Application.Orders.Commands.CreateOrder;

public record CreateOrderCommand(Guid CustomerId, IReadOnlyList<CreateOrderItem> Items)
    : IRequest<OrderDto>;

public record CreateOrderItem(string ProductName, int Quantity, decimal UnitPrice);
