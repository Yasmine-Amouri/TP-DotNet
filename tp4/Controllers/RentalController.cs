using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tp4.Models;
using tp4.Services;

namespace tp4.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRentalService _rentals;

    public RentalController(
        UserManager<ApplicationUser> userManager,
        IRentalService rentals)
    {
        _userManager = userManager;
        _rentals = rentals;
    }

    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var result = await _rentals.RentMovieAsync(movieId, userId, cancellationToken);
        if (!result.Success)
        {
            TempData["RentalError"] = result.ErrorMessage;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet]
    public async Task<IActionResult> MesLocations(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        return View(await _rentals.GetMyRentalsAsync(userId, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var rental = await _rentals.GetRentalDetailsForUserAsync(id, userId, cancellationToken);
        return rental is null ? NotFound() : View(rental);
    }
}
