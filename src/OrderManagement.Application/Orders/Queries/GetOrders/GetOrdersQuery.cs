using MediatR;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Orders.Dtos;

namespace OrderManagement.Application.Orders.Queries.GetOrders;

public record GetOrdersQuery(int Page = 1, int PageSize = 10) : IRequest<PagedResult<OrderDto>>;
