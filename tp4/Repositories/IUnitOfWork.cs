using Microsoft.EntityFrameworkCore;

namespace tp4.Repositories;

public interface IUnitOfWork<TContext>
    where TContext : DbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
