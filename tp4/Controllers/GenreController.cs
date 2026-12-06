using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp4.Models;
using tp4.Services;

namespace tp4.Controllers;

public class GenreController : Controller
{
    private readonly IMovieService _movies;

    public GenreController(IMovieService movies)
    {
        _movies = movies;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _movies.GetAllGenresAsync(cancellationToken));
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [Bind("Name")] Genre genre,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await _movies.CreateGenreAsync(genre, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var genre = await _movies.GetGenreByIdAsync(id, cancellationToken);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        Guid id,
        [Bind("Id,Name")] Genre genre,
        CancellationToken cancellationToken)
    {
        if (id != genre.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(genre);

        if (!await _movies.UpdateGenreAsync(genre, cancellationToken))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var genre = await _movies.GetGenreByIdAsync(id, cancellationToken);
        if (genre is null)
            return NotFound();

        ViewBag.CanDelete = await _movies.CanDeleteGenreAsync(id, cancellationToken);
        return View(genre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        if (!await _movies.DeleteGenreAsync(id, cancellationToken))
        {
            TempData["GenreDeleteError"] = "Le genre est introuvable ou contient encore des films.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        return RedirectToAction(nameof(Index));
    }
}
