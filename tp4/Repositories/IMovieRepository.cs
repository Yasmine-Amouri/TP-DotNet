using tp4.Data;
using tp4.Models;

namespace tp4.Repositories;

public interface IMovieRepository
    : IGenericRepository<Movie, CatalogDbContext>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(
        Guid genreId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetAvailableAsync(
        CancellationToken cancellationToken = default);
}