using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TP1_ASP_Core.Models;

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }
    public bool IsAvailable { get; set; } = true;
}