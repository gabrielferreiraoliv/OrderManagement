using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Orders.Dtos;

public record OrderDto(
    Guid Id,
    Guid CustomerId,
    string Status,
    DateTime CreatedAt,
    decimal TotalAmount,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto FromDomain(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status.ToString(),
        order.CreatedAt,
        order.TotalAmount,
        order.Items.Select(OrderItemDto.FromDomain).ToList());
}
