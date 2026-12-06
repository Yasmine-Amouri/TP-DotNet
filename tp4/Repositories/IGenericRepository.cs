using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace tp4.Repositories;

public interface IGenericRepository<TEntity, TContext>
    where TEntity : class
    where TContext : DbContext
{
    IQueryable<TEntity> Query();

    Task<IReadOnlyList<TEntity>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<TEntity?> GetByIdAsync(
        object id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TEntity>> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default);

    void Update(TEntity entity);

    void Remove(TEntity entity);
}
