using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Common.Interfaces;

// Order is the only aggregate that needs persistence, so a dedicated repository
// beats a generic IRepository<T> here.
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken);

    // Loads the order with its items, or null if it's not there.
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    // One page of orders, newest first, plus the total count.
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken);

    void Update(Order order);
}
