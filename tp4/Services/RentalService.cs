using Microsoft.EntityFrameworkCore;
using tp4.Data;
using tp4.Models;
using tp4.Repositories;
using tp4.ViewModels;

namespace tp4.Services;

public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental, RentalDbContext> _rentals;
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IMovieRepository _movies;

    public RentalService(
        IGenericRepository<Rental, RentalDbContext> rentals,
        IGenericRepository<Customer, RentalDbContext> customers,
        IMovieRepository movies)
    {
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
    }

    public async Task<IReadOnlyList<Rental>> GetLastRentalsAsync(
        int customerId,
        int n,
        CancellationToken cancellationToken = default)
    {
        if (n < 0)
            throw new ArgumentOutOfRangeException(nameof(n), "Le nombre de résultats ne peut pas être négatif.");

        return await _rentals.Query()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(n)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MostRentedMovieVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default)
    {
        if (top < 0)
            throw new ArgumentOutOfRangeException(nameof(top), "Le nombre de résultats ne peut pas être négatif.");

        var rentalCounts = await _rentals.Query()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new
            {
                MovieId = group.Key,
                RentalCount = group.Count()
            })
            .OrderByDescending(item => item.RentalCount)
            .ThenBy(item => item.MovieId)
            .Take(top)
            .ToListAsync(cancellationToken);

        var movieIds = rentalCounts.Select(item => item.MovieId).ToList();
        var movies = await _movies.Query()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToListAsync(cancellationToken);

        var titlesById = movies.ToDictionary(movie => movie.Id, movie => movie.Name);

        return rentalCounts
            .Where(item => titlesById.ContainsKey(item.MovieId))
            .Select(item => new MostRentedMovieVm
            {
                MovieId = item.MovieId,
                MovieTitle = titlesById[item.MovieId],
                RentalCount = item.RentalCount
            })
            .ToList();
    }

    public async Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync(
        CancellationToken cancellationToken = default)
    {
        var rentedMovieIds = await _rentals.Query()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return await _movies.Query()
            .Include(movie => movie.Genre)
            .Where(movie => !rentedMovieIds.Contains(movie.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync(
        CancellationToken cancellationToken = default)
    {
        var rentalCountsByCustomer = await _customers.Query()
            .GroupJoin(
                _rentals.Query(),
                customer => customer.Id,
                rental => rental.CustomerId,
                (customer, rentals) => rentals.Count())
            .ToListAsync(cancellationToken);

        return rentalCountsByCustomer.Count == 0
            ? 0
            : rentalCountsByCustomer.Average();
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var rentals = await _rentals.Query()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Select(rental => new
            {
                rental.MovieId,
                rental.RentedAt
            })
            .ToListAsync(cancellationToken);

        var movieIds = rentals
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToList();

        var movieTitles = await _movies.Query()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name, cancellationToken);

        return rentals
            .Select(rental => new RentalHistoryItemVm
            {
                MovieId = rental.MovieId,
                MovieTitle = movieTitles.TryGetValue(rental.MovieId, out var title)
                    ? title
                    : "Film supprimé du catalogue",
                RentedAt = rental.RentedAt
            })
            .ToList();
    }
}
