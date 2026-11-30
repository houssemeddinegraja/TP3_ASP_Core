using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TP1_ASP_Core.Models;

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public int CustomerId { get; set; }
    public DateTime RentedAt { get; set; } = DateTime.Now;
}