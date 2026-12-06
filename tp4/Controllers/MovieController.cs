using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp4.Models;
using tp4.Services;

namespace tp4.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movies;

    public MovieController(IMovieService movies)
    {
        _movies = movies;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _movies.GetAllMoviesAsync(cancellationToken));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var movie = await _movies.GetMovieByIdAsync(id, cancellationToken);
        return movie is null ? NotFound() : View(movie);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadGenresAsync(null, cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [Bind("Name,GenreId")] Movie movie,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId, cancellationToken);
            return View(movie);
        }

        await _movies.CreateMovieAsync(movie, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var movie = await _movies.GetMovieByIdAsync(id, cancellationToken);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId, cancellationToken);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,GenreId")] Movie movie,
        CancellationToken cancellationToken)
    {
        if (id != movie.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId, cancellationToken);
            return View(movie);
        }

        if (!await _movies.UpdateMovieAsync(movie, cancellationToken))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var movie = await _movies.GetMovieByIdAsync(id, cancellationToken);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        if (!await _movies.DeleteMovieAsync(id, cancellationToken))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync(Guid? selected, CancellationToken cancellationToken)
    {
        var genres = await _movies.GetAllGenresAsync(cancellationToken);
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selected);
    }
}
