using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.ViewModels;

namespace PerfumeShop.Controllers;

public class ProductsController : Controller
{
    private readonly ShopDbContext _db;

    public ProductsController(ShopDbContext db)
    {
        _db = db;
    }

    // GET /Products?q=rose&categoryId=2&minPrice=50&maxPrice=200&inStock=true&onSale=true&accord=woody&sort=price_asc
    // [FromQuery] binds all the search/filter/sort options from the query string into one GalleryFilter object.
    public async Task<IActionResult> Index([FromQuery] GalleryFilter filter)
    {
        var all = await _db.Products
            .Include(p => p.Category)
            .Where(p => !p.IsHidden && !p.IsDeleted)
            .OrderBy(p => p.CategoryId).ThenBy(p => p.Name)
            .ToListAsync();

        var vm = new GalleryViewModel
        {
            Filter = filter,
            Categories = await _db.Categories.OrderBy(c => c.Id).ToListAsync(),
            // chips: the accords that appear in the catalog, most common first
            AllAccords = all.SelectMany(p => p.AccordList.Select(a => a.Name))
                .GroupBy(n => n).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => g.Key).Take(14).ToList(),
            // popularity = total quantity sold (every order was paid; cancelled orders don't count)
            Sold = await _db.OrderItems.Where(i => i.Order!.Status != OrderStatus.Cancelled).GroupBy(i => i.ProductId)
                .Select(g => new { g.Key, Qty = g.Sum(i => i.Quantity) })
                .ToDictionaryAsync(x => x.Key, x => x.Qty),
        };

        // invalid options (e.g. min price above max price): show the message and the unfiltered catalog
        if (!ModelState.IsValid)
        {
            vm.Products = all;
            return View(vm);
        }

        // shortcut: filtering runs on the loaded list because the current price depends on discount
        // dates and the accords are a text field; fine for a catalog of ~30, move into the SQL query if it grows to thousands
        var now = DateTime.Now;
        IEnumerable<Product> list = all;
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            bool Has(string? s) => s != null && s.Contains(q, StringComparison.OrdinalIgnoreCase);
            list = list.Where(p => Has(p.Name) || Has(p.Brand) || Has(p.Category?.Name) || Has(p.Description)
                                   || Has(p.Specifications) || Has(p.Accords));
        }
        if (filter.CategoryId != null) list = list.Where(p => p.CategoryId == filter.CategoryId);
        if (filter.MinPrice != null) list = list.Where(p => p.CurrentPrice(now) >= filter.MinPrice);
        if (filter.MaxPrice != null) list = list.Where(p => p.CurrentPrice(now) <= filter.MaxPrice);
        if (filter.InStock) list = list.Where(p => p.InStock);
        if (filter.OnSale) list = list.Where(p => p.IsDiscountActive(now));
        if (!string.IsNullOrWhiteSpace(filter.Accord)) list = list.Where(p => p.AccordList.Any(a => a.Name == filter.Accord));

        list = filter.Sort switch
        {
            "price_asc" => list.OrderBy(p => p.CurrentPrice(now)),
            "price_desc" => list.OrderByDescending(p => p.CurrentPrice(now)),
            "popular" => list.OrderByDescending(p => vm.Sold.GetValueOrDefault(p.Id)).ThenBy(p => p.Name),
            _ => list,
        };

        vm.Products = list.ToList();
        return View(vm);
    }

    // GET /Products/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsHidden && !p.IsDeleted);

        if (product == null)
            return NotFound(); // HTTP 404: hidden, removed or wrong id

        ViewBag.Reviews = await _db.Reviews.Include(r => r.User).Where(r => r.ProductId == id)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        // the form shows only to a customer who bought it and hasn't reviewed it yet (ReviewsController checks again)
        if (User.IsInRole(Roles.Customer) && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            ViewBag.CanReview = await ReviewsController.HasBoughtAsync(_db, userId, id)
                && !await _db.Reviews.AnyAsync(r => r.ProductId == id && r.UserId == userId);
        return View(product);
    }
}
