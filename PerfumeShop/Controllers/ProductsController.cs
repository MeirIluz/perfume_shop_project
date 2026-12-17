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

    // GET /Products            -> all visible perfumes
    // GET /Products?accord=woody -> only perfumes that have that main accord (scent chips)
    public async Task<IActionResult> Index(string? accord)
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .Where(p => !p.IsHidden && !p.IsDeleted)
            .OrderBy(p => p.CategoryId).ThenBy(p => p.Name)
            .ToListAsync();

        // Chips: the accords that appear in the catalog, most common first
        var allAccords = products.SelectMany(p => p.AccordList.Select(a => a.Name))
            .GroupBy(n => n).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => g.Key).Take(14).ToList();

        // Accords is a text field, so filtering happens on the loaded list (fine for a catalog this size)
        if (!string.IsNullOrWhiteSpace(accord))
            products = products.Where(p => p.AccordList.Any(a => a.Name == accord)).ToList();

        return View(new GalleryViewModel { Products = products, AllAccords = allAccords, Accord = accord });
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

