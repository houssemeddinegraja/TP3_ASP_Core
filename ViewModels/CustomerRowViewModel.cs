using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TP1_ASP_Core.ViewModels;

public record CustomerRowViewModel(
    string Name, 
    string? Email, 
    string MembershipName, 
    int DiscountPercent
);