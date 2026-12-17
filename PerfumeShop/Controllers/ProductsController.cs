using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.ViewModels;

namespace PerfumeShop.Controllers;

public class ProductsController : Controller
{
    private readonly ShopDbContext _db;

    public ProductsController(ShopDbContext db)
    {
        _db = db;
    }

    // GET /Products
    public async Task<IActionResult> Index()
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .Where(p => !p.IsHidden && !p.IsDeleted)
            .OrderBy(p => p.CategoryId).ThenBy(p => p.Name)
            .ToListAsync();

        return View(new GalleryViewModel { Products = products });
    }

    // GET /Products/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsHidden && !p.IsDeleted);

        if (product == null)
            return NotFound(); // HTTP 404: hidden, removed or wrong id

        return View(product);
    }
}

