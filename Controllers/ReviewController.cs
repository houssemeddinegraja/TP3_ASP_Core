using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using TP1_ASP_Core.Data;
using TP1_ASP_Core.Models;

namespace TP1_ASP_Core.Controllers;

public class ReviewController : Controller
{
    private readonly IMongoCollection<Review> _reviews;
    private readonly ApplicationDbContext _catalog;

    public ReviewController(IMongoDatabase mongo, ApplicationDbContext catalog)
    {
        _reviews = mongo.GetCollection<Review>("reviews");
        _catalog = catalog;
    }

    public async Task<IActionResult> Index()
    {
        var reviews = await _reviews.Find(_ => true)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

        var movieIds = reviews.Select(r => r.MovieId).Distinct().ToList();
        ViewData["MovieNames"] = await _catalog.Movies.AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return View(reviews);
    }

    public async Task<IActionResult> Create()
    {
        await LoadMoviesAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, string author, int rating, string? comment, string? tags)
    {
        if (string.IsNullOrWhiteSpace(author) || rating < 1 || rating > 5)
        {
            ModelState.AddModelError(string.Empty, "L'auteur est obligatoire et la note doit être entre 1 et 5.");
            await LoadMoviesAsync();
            return View();
        }

        var review = new Review
        {
            MovieId = movieId,
            Author = author,
            Rating = rating,
            Comment = comment,
            Tags = (tags ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList()
        };

        await _reviews.InsertOneAsync(review);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMoviesAsync()
    {
        var movies = await _catalog.Movies.AsNoTracking().OrderBy(m => m.Name).ToListAsync();
        ViewData["MovieId"] = new SelectList(movies, "Id", "Name");
    }
}