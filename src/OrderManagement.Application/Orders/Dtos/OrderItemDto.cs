using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Orders.Dtos;

public record OrderItemDto(
    Guid Id,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal)
{
    public static OrderItemDto FromDomain(OrderItem item) => new(
        item.Id,
        item.ProductName,
        item.Quantity,
        item.UnitPrice,
        item.LineTotal);
}
