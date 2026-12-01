using Microsoft.EntityFrameworkCore;
using TP1_ASP_Core.Data;
using TP1_ASP_Core.Models;

namespace TP1_ASP_Core.Services;

public record RentalResult(bool Success, string? Error = null);

public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        var updated = await _catalog.Movies
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));

        if (updated == 0)
            return new RentalResult(false, "Ce film n'est pas disponible.");

        try
        {
            _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId });
            await _rental.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception)
        {
            await _catalog.Movies
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
            return new RentalResult(false, "La location a échoué, le film a été remis à disposition.");
        }
    }
}