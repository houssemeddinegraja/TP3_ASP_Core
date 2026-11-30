using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace TP1_ASP_Core.Models;

public class MembershipType
{
    public int Id { get; set; }
    [Required, StringLength(50)]
    public string Name { get; set; } = "";
    public int DiscountPercent { get; set; }
}
