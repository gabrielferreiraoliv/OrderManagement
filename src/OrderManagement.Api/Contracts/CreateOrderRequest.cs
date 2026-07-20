namespace OrderManagement.Api.Contracts;

public record CreateOrderRequest(Guid CustomerId, IReadOnlyList<CreateOrderItemRequest> Items);

public record CreateOrderItemRequest(string ProductName, int Quantity, decimal UnitPrice);
