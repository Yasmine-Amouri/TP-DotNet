using tp4.Models;

namespace tp4.Repositories;

public interface IReviewRepository
{
    Task<IReadOnlyList<Review>> GetByMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Review review,
        CancellationToken cancellationToken = default);

    Task<double> GetAverageRatingAsync(
        int movieId,
        CancellationToken cancellationToken = default);
}