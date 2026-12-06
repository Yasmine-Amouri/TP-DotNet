using Microsoft.EntityFrameworkCore;
using tp4.Data;
using tp4.Models;

namespace tp4.Repositories;

public class MovieRepository
    : GenericRepository<Movie, CatalogDbContext>,
      IMovieRepository
{
    public MovieRepository(CatalogDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(
        Guid genreId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync(
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .ToListAsync(cancellationToken);
    }
}