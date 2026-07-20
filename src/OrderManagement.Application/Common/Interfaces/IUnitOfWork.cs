namespace OrderManagement.Application.Common.Interfaces;

// Separate from the repository so handlers decide when to commit.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
