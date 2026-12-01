using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace TP1_ASP_Core.Models;

public class Movie
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }
    public bool IsAvailable { get; set; } = true;
}