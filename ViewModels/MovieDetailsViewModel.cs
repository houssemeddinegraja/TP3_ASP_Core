using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using TP1_ASP_Core.Models;

namespace TP1_ASP_Core.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
}