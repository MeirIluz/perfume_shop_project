using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.ViewModels;

namespace PerfumeShop.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ShopDbContext _db;

    public HomeController(ILogger<HomeController> logger, ShopDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        // Live count from the database: changes when products are added, hidden or removed
        int count = await _db.Products.CountAsync(p => !p.IsHidden && !p.IsDeleted);

        // "Perfume of the day": a different in-stock perfume each day, picked from the database
        var available = _db.Products.Where(p => !p.IsHidden && !p.IsDeleted && p.Stock > 0).OrderBy(p => p.Id);
        int n = await available.CountAsync();
        var featured = n == 0 ? null : await available.Skip(DateTime.Today.DayOfYear % n).FirstAsync();

        return View(new HomeViewModel { ProductCount = count, Featured = featured });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    // Friendly page for error status codes (404, 400, 403...) - wired up with UseStatusCodePagesWithReExecute in Program.cs.
    // The original status code is kept, so the browser and DevTools still see e.g. 404.
    [Route("/Home/Status/{code:int}")]
    public IActionResult Status(int code)
    {
        ViewBag.Code = code;
        return View();
    }

    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
