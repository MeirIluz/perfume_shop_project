using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;

namespace PerfumeShop.Controllers;

// "My orders": a customer sees only their own orders. The filter is by the id inside the login cookie,
// never by an id from the URL, so nobody can open someone else's order by changing a number.
[Authorize(Roles = Roles.Customer)]
public class OrdersController : Controller
{
    private readonly ShopDbContext _db;

    public OrdersController(ShopDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var orders = await _db.Orders.Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        return View(orders);
    }

    // POST /Orders/Cancel/5: the customer cancels their own order before it ships; the stock goes back
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var error = await OrderCancellation.CancelAsync(_db, id, userId);
        if (error != null) TempData["Error"] = error;
        else TempData["Message"] = $"Order #{id} was cancelled. You won't be charged, and the perfumes are back on the shelf.";
        return RedirectToAction(nameof(Index));
    }
}
