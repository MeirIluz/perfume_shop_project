using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;

namespace PerfumeShop.Controllers;

// Every action here needs the Admin role. The check runs on the server for each request:
// a guest is sent to the login page, a customer gets 403 Access denied.
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly ShopDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AdminController(ShopDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await _db.Products.CountAsync(p => !p.IsDeleted);
        ViewBag.LowStock = await _db.Products.CountAsync(p => !p.IsDeleted && p.Stock <= 3);
        ViewBag.Customers = await _db.Users.CountAsync(u => u.Role == Roles.Customer);
        ViewBag.Orders = await _db.Orders.CountAsync();
        ViewBag.Pending = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
        ViewBag.Revenue = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => (decimal?)o.Total) ?? 0;
        return View();
    }

    // ---------------- Products ----------------

    // GET /Admin/Products: every product that wasn't removed, hidden ones included
    public async Task<IActionResult> Products() =>
        View(await _db.Products.Include(p => p.Category).Where(p => !p.IsDeleted)
            .OrderBy(p => p.CategoryId).ThenBy(p => p.Name).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        await LoadCategoriesAsync();
        return View("ProductForm", new Product { ColorHex = "#C9A96E" });
    }

    // [Bind] lists the fields the form may set, so a crafted request can't set Id, IsDeleted etc. (over-posting)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(
        [Bind("Name,Brand,Description,ImageUrl,CategoryId,Price,Stock,Specifications,Accords,ColorHex,IsHidden,DiscountPrice,DiscountStart,DiscountEnd")] Product product,
        IFormFile? photo)
    {
        await CheckCategoryAsync(product);
        await SavePhotoAsync(product, photo);
        if (!ModelState.IsValid) { await LoadCategoriesAsync(); return View("ProductForm", product); }

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Message"] = $"{product.Name} was added.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product == null) return NotFound();
        await LoadCategoriesAsync();
        return View("ProductForm", product);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id,
        [Bind("Name,Brand,Description,ImageUrl,CategoryId,Price,Stock,Specifications,Accords,ColorHex,IsHidden,DiscountPrice,DiscountStart,DiscountEnd")] Product form,
        IFormFile? photo, int? originalStock)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product == null) return NotFound();

        form.Id = id;
        await CheckCategoryAsync(form);
        await SavePhotoAsync(form, photo);
        if (!ModelState.IsValid) { ViewBag.OriginalStock = originalStock; await LoadCategoriesAsync(); return View("ProductForm", form); }

        // originalStock = the stock when the form was opened. If the admin didn't change it, keep the stock the
        // database has now: customers may have bought some while the form was open, and saving must not undo that.
        if (form.Stock == originalStock) form.Stock = product.Stock;

        // copy the allowed fields onto the tracked entity; EF writes only what changed
        _db.Entry(product).CurrentValues.SetValues(form);
        product.IsDeleted = false;
        await _db.SaveChangesAsync();
        TempData["Message"] = $"{product.Name} was saved.";
        return RedirectToAction(nameof(Products));
    }

    // Quick stock top-up from the product list
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restock(int id, int amount)
    {
        if (amount is < 1 or > 10000)
        {
            TempData["Error"] = "Restock amount must be between 1 and 10,000.";
            return RedirectToAction(nameof(Products));
        }
        var changed = await _db.Products.Where(p => p.Id == id && !p.IsDeleted && p.Stock + amount <= Product.MaxStock)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + amount));
        TempData[changed == 1 ? "Message" : "Error"] = changed == 1 ? $"Added {amount} units to stock." : "Product not found, or its stock would pass 100,000 units.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHidden(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product == null) return NotFound();
        product.IsHidden = !product.IsHidden;
        await _db.SaveChangesAsync();
        TempData["Message"] = product.IsHidden ? $"{product.Name} is hidden from the shop and the AI." : $"{product.Name} is visible again.";
        return RedirectToAction(nameof(Products));
    }

    // "Remove" = soft delete: the row stays so past orders still point at it, but it disappears from the shop, the AI and carts
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveProduct(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product == null) return NotFound();
        product.IsDeleted = true;
        await _db.CartItems.Where(c => c.ProductId == id).ExecuteDeleteAsync();
        await _db.SaveChangesAsync();
        TempData["Message"] = $"{product.Name} was removed. Past orders that include it are kept.";
        return RedirectToAction(nameof(Products));
    }

    // the list on the page has only real categories, but a crafted request can send any id
    private async Task CheckCategoryAsync(Product product)
    {
        if (product.CategoryId > 0 && !await _db.Categories.AnyAsync(c => c.Id == product.CategoryId))
            ModelState.AddModelError(nameof(Product.CategoryId), "This category doesn't exist. Please choose another one.");
    }

    private async Task LoadCategoriesAsync() =>
        ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

    // Optional photo upload: checked by type and size, saved under wwwroot/images/products with a new random name
    private async Task SavePhotoAsync(Product product, IFormFile? photo)
    {
        if (photo == null || photo.Length == 0) return;
        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
        {
            ModelState.AddModelError("photo", "The photo must be a PNG, JPG or WEBP file.");
            return;
        }
        if (photo.Length > 2 * 1024 * 1024)
        {
            ModelState.AddModelError("photo", "The photo must be smaller than 2 MB.");
            return;
        }
        if (!ModelState.IsValid) return;   // don't keep files for a form that will be rejected
        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(_env.WebRootPath, "images", "products", name);
        await using (var file = System.IO.File.Create(path)) await photo.CopyToAsync(file);
        product.ImageUrl = $"/images/products/{name}";
        ModelState.Remove(nameof(Product.ImageUrl));
    }

    // ---------------- Categories ----------------

    public async Task<IActionResult> Categories()
    {
        ViewBag.Counts = await _db.Products.Where(p => !p.IsDeleted).GroupBy(p => p.CategoryId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(await _db.Categories.OrderBy(c => c.Id).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(int id, string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 50)
            TempData["Error"] = "A category name needs 1 to 50 characters.";
        else if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
            TempData["Error"] = $"There is already a category called {name}.";
        else
        {
            if (id == 0) _db.Categories.Add(new Category { Name = name });
            else
            {
                var cat = await _db.Categories.FindAsync(id);
                if (cat == null) return NotFound();
                cat.Name = name;
            }
            await _db.SaveChangesAsync();
            TempData["Message"] = id == 0 ? $"Category {name} was added." : "Category renamed.";
        }
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        // removed products still belong to their category (old orders need them), so they count too
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
            TempData["Error"] = $"{cat.Name} still has products. Move them to another category first.";
        else
        {
            _db.Categories.Remove(cat);
            await _db.SaveChangesAsync();
            TempData["Message"] = $"Category {cat.Name} was deleted.";
        }
        return RedirectToAction(nameof(Categories));
    }

    // ---------------- Orders ----------------

    public async Task<IActionResult> Orders(OrderStatus? status)
    {
        ViewBag.Status = status;
        var q = _db.Orders.Include(o => o.User).Include(o => o.Items).AsQueryable();
        if (status != null) q = q.Where(o => o.Status == status);
        return View(await q.OrderByDescending(o => o.CreatedAt).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, OrderStatus status, string? returnUrl)
    {
        // an unknown value (e.g. "Lost") fails model binding -> 400 instead of silently becoming Pending
        if (!ModelState.IsValid || !Enum.IsDefined(status)) return BadRequest();
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();
        var back = Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : (IActionResult)RedirectToAction(nameof(Orders));
        if (order.Status == status) return back;

        if (status == OrderStatus.Cancelled)
        {
            var error = await OrderCancellation.CancelAsync(_db, id, null);   // also puts the stock back
            if (error != null) TempData["Error"] = error;
            else TempData["Message"] = $"Order #{id} was cancelled and its perfumes are back in stock.";
            return back;
        }
        // A cancelled order already gave its stock back, so it must stay cancelled. The check and the change are one
        // SQL command, so a customer who cancels at the same moment can't be overwritten.
        var changed = await _db.Orders.Where(o => o.Id == id && o.Status != OrderStatus.Cancelled)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status));
        if (changed == 0) TempData["Error"] = $"Order #{id} was cancelled and its stock returned, so its status can't change any more.";
        else TempData["Message"] = $"Order #{id} is now {status}.";
        return back;
    }

    // ---------------- Customers ----------------

    public async Task<IActionResult> Customers() =>
        View(await _db.Users.Where(u => u.Role == Roles.Customer).Include(u => u.Orders)
            .OrderBy(u => u.FullName).ToListAsync());

    public async Task<IActionResult> Customer(int id)
    {
        var user = await _db.Users.Include(u => u.Orders).ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Customer);
        if (user == null) return NotFound();
        return View(user);
    }
}
