using tp4.Models;
using tp4.ViewModels;

namespace tp4.Services;

public interface IMovieService
{
    Task<IReadOnlyList<Movie>> GetMoviesByGenreNameAsync(
        string genreName,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetMoviesOrderedAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(
        Guid genreId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenreAsync(
        Guid genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> SearchAsync(
        string? keyword,
        Guid? genreId,
        bool onlyAvailable,
        CancellationToken cancellationToken = default);

    Task<bool> CanDeleteGenreAsync(
        Guid genreId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetAllMoviesAsync(
        CancellationToken cancellationToken = default);

    Task<Movie?> GetMovieByIdAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Genre>> GetAllGenresAsync(
        CancellationToken cancellationToken = default);

    Task<Genre?> GetGenreByIdAsync(
        Guid genreId,
        CancellationToken cancellationToken = default);

    Task CreateMovieAsync(Movie movie, CancellationToken cancellationToken = default);
    Task<bool> UpdateMovieAsync(Movie movie, CancellationToken cancellationToken = default);
    Task<bool> DeleteMovieAsync(int movieId, CancellationToken cancellationToken = default);
    Task CreateGenreAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<bool> UpdateGenreAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<bool> DeleteGenreAsync(Guid genreId, CancellationToken cancellationToken = default);
}
