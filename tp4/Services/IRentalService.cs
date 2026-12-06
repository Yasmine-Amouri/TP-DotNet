using tp4.Models;
using tp4.ViewModels;

namespace tp4.Services;

public interface IRentalService
{
    Task<IReadOnlyList<Rental>> GetLastRentalsAsync(
        int customerId,
        int n,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MostRentedMovieVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync(
        CancellationToken cancellationToken = default);

    Task<double> GetAverageRentalsPerCustomerAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default);
}
