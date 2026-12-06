using MongoDB.Driver;
using tp4.Models;

namespace tp4.Repositories;

public class MongoReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public MongoReviewRepository(IMongoClient client, IConfiguration configuration)
    {
        var databaseName = configuration["MongoDb:Database"]
            ?? throw new InvalidOperationException("MongoDb:Database is missing.");

        _reviews = client.GetDatabase(databaseName).GetCollection<Review>("reviews");
    }

    public async Task<IReadOnlyList<Review>> GetByMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        return await _reviews
            .Find(review => review.MovieId == movieId)
            .SortByDescending(review => review.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(
        Review review,
        CancellationToken cancellationToken = default)
    {
        return _reviews.InsertOneAsync(
            review,
            cancellationToken: cancellationToken);
    }

    public async Task<double> GetAverageRatingAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var reviews = await _reviews
            .Find(review => review.MovieId == movieId)
            .Project(review => review.Rating)
            .ToListAsync(cancellationToken);

        return reviews.Count == 0 ? 0 : reviews.Average();
    }
}
