using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP1_ASP_Core.Data;
using TP1_ASP_Core.Models;
using TP1_ASP_Core.ViewModels;

namespace TP1_ASP_Core.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalController(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rental.Rentals.AsNoTracking()
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var customers = await _rental.Customers.AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name);

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var movies = await _catalog.Movies.AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        var rows = rentals.Select(r => new RentalRowViewModel(
            r.Id,
            movies.GetValueOrDefault(r.MovieId, $"Film introuvable (#{r.MovieId})"),
            customers.GetValueOrDefault(r.CustomerId, $"Client introuvable (#{r.CustomerId})"),
            r.RentedAt)).ToList();

        return View(rows);
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int customerId, bool simulateFailure = false)
    {
        var movie = await _catalog.Movies.FindAsync(movieId);

        if (movie == null || !movie.IsAvailable)
        {
            ModelState.AddModelError(string.Empty, "Ce film n'est pas disponible.");
            await LoadListsAsync();
            return View();
        }

        _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId });
        await _rental.SaveChangesAsync();

        if (simulateFailure)
        {
            throw new InvalidOperationException("Panne simulée entre les deux SaveChanges.");
        }

        movie.IsAvailable = false;
        await _catalog.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        var availableMovies = await _catalog.Movies.AsNoTracking()
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.Name)
            .ToListAsync();

        var customers = await _rental.Customers.AsNoTracking().ToListAsync();

        ViewData["MovieId"] = new SelectList(availableMovies, "Id", "Name");
        ViewData["CustomerId"] = new SelectList(customers, "Id", "Name");
    }
}