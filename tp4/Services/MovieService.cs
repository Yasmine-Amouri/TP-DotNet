using Microsoft.EntityFrameworkCore;
using tp4.Data;
using tp4.Models;
using tp4.Repositories;
using tp4.ViewModels;

namespace tp4.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre, CatalogDbContext> _genres;

    public MovieService(
        IMovieRepository movies,
        IGenericRepository<Genre, CatalogDbContext> genres)
    {
        _movies = movies;
        _genres = genres;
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

        // Version 1 
        var query = _movies.Query()
        .Include(movie => movie.Genre)
        .Where(movie => movie.GenreId == genreId && movie.IsAvailable)
        .OrderBy(movie => movie.Name)
        .ThenBy(movie => movie.Genre!.Name)
        .Skip((page - 1) * pageSize)
        .Take(pageSize);

        var sql = query.ToQueryString();
        Console.WriteLine(sql);

        var movies = await query.ToListAsync(cancellationToken); 

        // Version 2 
        /*var allMatchingMovies = _movies.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId && movie.IsAvailable)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name);

        Console.WriteLine(allMatchingMovies.ToQueryString());

        var allMovies = await allMatchingMovies.ToListAsync(cancellationToken);

        var movies = allMovies
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();*/

        return movies;
    }

    public async Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync(
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Select(movie => new MovieListItemVm
            {
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(
        CancellationToken cancellationToken = default)
    {
        return await _genres.Query()
            .GroupJoin(
                _movies.Query(),
                genre => genre.Id,
                movie => movie.GenreId,
                (genre, movies) => new GenreMovieCountVm
                {
                    GenreId = genre.Id,
                    GenreName = genre.Name,
                    MovieCount = movies.Count()
                })
            .OrderByDescending(item => item.MovieCount)
            .ThenBy(item => item.GenreName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movie>> SearchAsync(
        string? keyword,
        Guid? genreId,
        bool onlyAvailable,
        CancellationToken cancellationToken = default)
    {
        var query = _movies.Query()
            .Include(movie => movie.Genre)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalizedKeyword = keyword.Trim().ToLower();
            query = query.Where(movie =>
                movie.Name.ToLower().Contains(normalizedKeyword)
                || (movie.Genre != null
                    && movie.Genre.Name.ToLower().Contains(normalizedKeyword)));
        }

        if (genreId.HasValue)
            query = query.Where(movie => movie.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(movie => movie.IsAvailable);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<bool> CanDeleteGenreAsync(
        Guid genreId,
        CancellationToken cancellationToken = default)
    {
        var genreExists = await _genres.Query()
            .AnyAsync(genre => genre.Id == genreId, cancellationToken);

        if (!genreExists)
            return false;

        return await _movies.Query()
            .AllAsync(movie => movie.GenreId != genreId, cancellationToken);
    }
}
