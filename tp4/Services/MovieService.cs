using Microsoft.EntityFrameworkCore;
using tp4.Models;
using tp4.Repositories;

namespace tp4.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;

    public MovieService(IMovieRepository movies)
    {
        _movies = movies;
    }

    public async Task<IReadOnlyList<Movie>> GetMoviesByGenreNameAsync(
        string genreName,
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.Genre != null
                         && movie.Genre.Name == genreName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movie>> GetMoviesOrderedAsync(
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(
        Guid genreId,
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenreAsync(
        Guid genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            throw new ArgumentOutOfRangeException(nameof(page), "La page doit être au moins 1.");

        if (pageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "La taille de page doit être au moins 1.");

        return await _movies.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId && movie.IsAvailable)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}
