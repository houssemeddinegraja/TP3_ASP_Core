using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP1_ASP_Core.Data;
using TP1_ASP_Core.Models;
using TP1_ASP_Core.ViewModels;

namespace TP1_ASP_Core.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string method = "include")
    {
        List<CustomerRowViewModel> rows;

        if (method == "select")
        {
            var query = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerRowViewModel(
                    c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent));

            ViewData["Sql"] = query.ToQueryString();
            rows = await query.ToListAsync();
        }
        else
        {
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            ViewData["Sql"] = query.ToQueryString();
            var customers = await query.ToListAsync();
            rows = customers.Select(c => new CustomerRowViewModel(
                c.Name, c.Email, c.MembershipType?.Name ?? "", c.MembershipType?.DiscountPercent ?? 0)).ToList();
        }

        ViewData["Method"] = method;
        return View(rows);
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { 
                Text = m.Name, 
                Value = m.Id.ToString() 
            }).ToList();
            ViewBag.Errors = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .ToList();

            return View(c);
        }
        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
        .AsNoTracking()
        .Select(m => new SelectListItem { 
            Text = m.Name, 
            Value = m.Id.ToString() 
        }).ToList();
    }

}