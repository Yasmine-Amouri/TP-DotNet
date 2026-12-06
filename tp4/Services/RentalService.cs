using Microsoft.AspNetCore.Identity;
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
    private readonly IUnitOfWork<RentalDbContext> _rentalUnitOfWork;
    private readonly IUnitOfWork<CatalogDbContext> _catalogUnitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<RentalService> _logger;

    public RentalService(
        IGenericRepository<Rental, RentalDbContext> rentals,
        IGenericRepository<Customer, RentalDbContext> customers,
        IMovieRepository movies,
        IUnitOfWork<RentalDbContext> rentalUnitOfWork,
        IUnitOfWork<CatalogDbContext> catalogUnitOfWork,
        UserManager<ApplicationUser> userManager,
        ILogger<RentalService> logger)
    {
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
        _rentalUnitOfWork = rentalUnitOfWork;
        _catalogUnitOfWork = catalogUnitOfWork;
        _userManager = userManager;
        _logger = logger;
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
                rental.Id,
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
                RentalId = rental.Id,
                MovieId = rental.MovieId,
                MovieTitle = movieTitles.TryGetValue(rental.MovieId, out var title)
                    ? title
                    : "Film supprimé du catalogue",
                RentedAt = rental.RentedAt
            })
            .ToList();
    }

    public async Task<RentalOperationResult> RentMovieAsync(
        int movieId,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(identityUserId);
        if (user?.CustomerId is not int customerId)
            return RentalOperationResult.Failed("Aucun client n'est associé à ce compte.");

        var movie = await _movies.GetByIdAsync(movieId, cancellationToken);
        if (movie is null)
            return RentalOperationResult.Failed("Film introuvable.");

        if (!movie.IsAvailable)
            return RentalOperationResult.Failed("Ce film n'est plus disponible.");

        movie.IsAvailable = false;
        try
        {
            await _catalogUnitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return RentalOperationResult.Failed("Un autre client vient de louer ce film.");
        }

        var rental = new Rental
        {
            MovieId = movie.Id,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        try
        {
            await _rentals.AddAsync(rental, cancellationToken);
            await _rentalUnitOfWork.SaveChangesAsync(cancellationToken);
            return RentalOperationResult.Succeeded();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Rental insert failed for movie {MovieId}.", movieId);
            _rentals.Remove(rental);

            try
            {
                await _rentalUnitOfWork.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception compensationException)
            {
                _logger.LogError(compensationException,
                    "Could not clean up the failed rental insert for movie {MovieId}.", movieId);
            }

            movie.IsAvailable = true;
            try
            {
                await _catalogUnitOfWork.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception compensationException)
            {
                _logger.LogCritical(compensationException,
                    "Could not restore availability for movie {MovieId}.", movieId);
            }

            return RentalOperationResult.Failed("La location n'a pas pu être enregistrée.");
        }
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetMyRentalsAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(identityUserId);
        if (user?.CustomerId is not int customerId)
            return Array.Empty<RentalHistoryItemVm>();

        return await GetRentalHistoryAsync(customerId, cancellationToken);
    }

    public async Task<RentalHistoryItemVm?> GetRentalDetailsForUserAsync(
        int rentalId,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(identityUserId);
        if (user?.CustomerId is not int customerId)
            return null;

        var rental = await _rentals.Query()
            .Where(item => item.Id == rentalId && item.CustomerId == customerId)
            .Select(item => new
            {
                item.Id,
                item.MovieId,
                item.RentedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (rental is null)
            return null;

        var movieTitle = await _movies.Query()
            .Where(movie => movie.Id == rental.MovieId)
            .Select(movie => movie.Name)
            .FirstOrDefaultAsync(cancellationToken);

        return new RentalHistoryItemVm
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieTitle = movieTitle ?? "Film supprimé du catalogue",
            RentedAt = rental.RentedAt
        };
    }
}
