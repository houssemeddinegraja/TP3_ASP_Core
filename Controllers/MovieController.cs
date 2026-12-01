using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP1_ASP_Core.Data;
using TP1_ASP_Core.Models;
using TP1_ASP_Core.ViewModels;
using TP1_ASP_Core.Services;
using MongoDB.Driver;

namespace TP1_ASP_Core.Controllers
{
    [Route("Movie")]
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _db;

        // public MovieController(ApplicationDbContext db) => _db = db;

        private readonly RentalService _rentals;
        private readonly RentalDbContext _rentalDb;
        private readonly IMongoCollection<Review> _reviews;


        private static readonly List<Customer> customers = new()
        {
            new Customer { Id = 1, Name = "Customer 1" },
            new Customer { Id = 2, Name = "Customer 2" },
            new Customer { Id = 3, Name = "Customer 3" },
        };

        public MovieController(ApplicationDbContext db, RentalService rentals, RentalDbContext rentalDb, IMongoDatabase mongo)
        {
            _db = db;
            _rentals = rentals;
            _rentalDb = rentalDb;
            _reviews = mongo.GetCollection<Review>("reviews");
        }

        private async Task LoadGenresAsync(Guid? selectedId = null)
        {
            var genres = await _db.Genres.AsNoTracking().ToListAsync();
            ViewData["GenreId"] = new SelectList(genres, "Id", "Name", selectedId);
        }

        [Route("")]
        [Route("Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            pageSize = Math.Clamp(pageSize, 1, 50);

            IQueryable<Movie> query = _db.Movies.Include(m => m.Genre).AsNoTracking();

            query = sortOrder switch
            {
                "name" => query.OrderBy(m => m.Name),
                "name_desc" => query.OrderByDescending(m => m.Name),
                "genre" => query.OrderBy(m => m.Genre!.Name),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name),
                _ => query.OrderBy(m => m.Id)
            };

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var movies = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["CurrentSort"] = sortOrder;
            ViewData["NameSortParam"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSortParam"] = sortOrder == "genre" ? "genre_desc" : "genre";
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = totalPages;

            return View(movies);
        }
        [Route("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }
            var customers = await _rentalDb.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            ViewData["CustomerId"] = new SelectList(customers, "Id", "Name");
            
            var reviews = await _reviews.Find(r => r.MovieId == id)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                Reviews = reviews,
                AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0
            };
            return View(vm);
        }

        [HttpPost("AddReview/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, string author, int rating, string? comment, string? tags)
        {
            if (string.IsNullOrWhiteSpace(author) || rating < 1 || rating > 5)
            {
                TempData["Error"] = "L'auteur est obligatoire et la note doit être entre 1 et 5.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var review = new Review
            {
                MovieId = id,
                Author = author,
                Rating = rating,
                Comment = comment,
                Tags = (tags ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList()
            };

            await _reviews.InsertOneAsync(review);
            TempData["Success"] = "Avis ajouté.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,ImageUrl,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }
            movie.IsAvailable = true;
            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.Movies.FindAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,ImageUrl,GenreId")] Movie movie)
        {
            if (id != movie.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            _db.Movies.Update(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }
            return View(movie);
        }

        [HttpPost("Delete/{id:int}"), ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.Movies.FindAsync(id);

            if (movie != null)
            {
                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [Route("List")]
        public async Task<IActionResult> List()
            => View(await _db.Movies.AsNoTracking().ToListAsync());

        [Route("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int? month, int year)
        {
            if (month == null)
            {
                return Content($"Films sortis en {year}");
            }
            return Content($"Films sortis en {month}/{year}");
        }

        [Route("Customers")]
        public IActionResult Customers()
        {
            var viewModel = new MovieCustomerViewModel
            {
                Movie = new Movie { Id = 1, Name = "Movie 1" },
                Customers = customers
            };
            return View(viewModel);
        }

        [Route("CustomerDetails/{id:int}")]
        public IActionResult CustomerDetails(int id)
        {
            var customer = customers.FirstOrDefault(c => c.Id == id);

            if (customer == null)
            {
                return Content("Client introuvable");
            }
            return Content($"Client : {customer.Name}");
        }

        [HttpPost("Rent/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            var result = await _rentals.RentAsync(id, customerId);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Film loué avec succès." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}