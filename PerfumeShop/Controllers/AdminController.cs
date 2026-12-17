using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;

namespace PerfumeShop.Controllers;

// Every action here needs the Admin role. The check runs on the server for each request:
// a guest is sent to the login page, a customer gets 403 Access denied.
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly ShopDbContext _db;

    public AdminController(ShopDbContext db)
    {
        _db = db;
    }

    // shortcut: only the dashboard numbers so far; product, category, order and customer pages come in the admin step
    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await _db.Products.CountAsync(p => !p.IsDeleted);
        ViewBag.Customers = await _db.Users.CountAsync(u => u.Role == Roles.Customer);
        ViewBag.Orders = await _db.Orders.CountAsync();
        ViewBag.Pending = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
        return View();
    }
}
