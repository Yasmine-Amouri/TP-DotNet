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
    private readonly IUnitOfWork<CatalogDbContext> _unitOfWork;

    public MovieService(
        IMovieRepository movies,
        IGenericRepository<Genre, CatalogDbContext> genres,
        IUnitOfWork<CatalogDbContext> unitOfWork)
    {
        _movies = movies;
        _genres = genres;
        _unitOfWork = unitOfWork;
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

    public async Task<IReadOnlyList<Movie>> GetAllMoviesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Movie?> GetMovieByIdAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return await _movies.Query()
            .Include(movie => movie.Genre)
            .FirstOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);
    }

    public async Task<IReadOnlyList<Genre>> GetAllGenresAsync(
        CancellationToken cancellationToken = default)
    {
        return await _genres.Query()
            .OrderBy(genre => genre.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Genre?> GetGenreByIdAsync(
        Guid genreId,
        CancellationToken cancellationToken = default)
    {
        return await _genres.Query()
            .FirstOrDefaultAsync(genre => genre.Id == genreId, cancellationToken);
    }

    public async Task CreateMovieAsync(
        Movie movie,
        CancellationToken cancellationToken = default)
    {
        movie.IsAvailable = true;
        await _movies.AddAsync(movie, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateMovieAsync(
        Movie input,
        CancellationToken cancellationToken = default)
    {
        var movie = await _movies.GetByIdAsync(input.Id, cancellationToken);
        if (movie is null)
            return false;

        movie.Name = input.Name;
        movie.GenreId = input.GenreId;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, cancellationToken);
        if (movie is null)
            return false;

        _movies.Remove(movie);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task CreateGenreAsync(
        Genre genre,
        CancellationToken cancellationToken = default)
    {
        await _genres.AddAsync(genre, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateGenreAsync(
        Genre input,
        CancellationToken cancellationToken = default)
    {
        var genre = await _genres.GetByIdAsync(input.Id, cancellationToken);
        if (genre is null)
            return false;

        genre.Name = input.Name;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteGenreAsync(
        Guid genreId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanDeleteGenreAsync(genreId, cancellationToken))
            return false;

        var genre = await _genres.GetByIdAsync(genreId, cancellationToken);
        if (genre is null)
            return false;

        _genres.Remove(genre);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
