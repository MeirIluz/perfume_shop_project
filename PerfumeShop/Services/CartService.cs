using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;

namespace PerfumeShop.Services;

// One line of the cart as the pages show it. Prices are always read fresh from the database.
public record CartLine(Product Product, int Quantity)
{
    public decimal UnitPrice(DateTime now) => Product.CurrentPrice(now);
    public decimal Discount(DateTime now) => (Product.Price - Product.CurrentPrice(now)) * Quantity;
    public decimal LineTotal(DateTime now) => Product.CurrentPrice(now) * Quantity;
    public bool Available => !Product.IsHidden && !Product.IsDeleted && Product.Stock >= Quantity;
}

// The cart lives in two places:
//  - guests: in the session (a server-side store; the browser only holds the session cookie), as JSON {productId: quantity}
//  - customers: in the CartItems table, so it is still there next time they log in
// When a guest logs in, MergeGuestCartAsync moves the session cart into the database.
public class CartService
{
    public const int MaxPerLine = 10;
    private const string SessionKey = "cart";
    private readonly ShopDbContext _db;
    private readonly IHttpContextAccessor _http;

    public CartService(ShopDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    private HttpContext Ctx => _http.HttpContext!;
    private int? CustomerId =>
        Ctx.User.IsInRole(Roles.Customer) && int.TryParse(Ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public bool IsAdmin => Ctx.User.IsInRole(Roles.Admin);

    private Dictionary<int, int> ReadSession() =>
        Ctx.Session.GetString(SessionKey) is { } json ? JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new() : new();
    private void WriteSession(Dictionary<int, int> cart) => Ctx.Session.SetString(SessionKey, JsonSerializer.Serialize(cart));

    // productId -> quantity, from wherever this visitor's cart lives
    private async Task<Dictionary<int, int>> RawAsync() =>
        CustomerId is int uid
            ? await _db.CartItems.Where(c => c.UserId == uid).ToDictionaryAsync(c => c.ProductId, c => c.Quantity)
            : ReadSession();

    public async Task<int> CountAsync() => IsAdmin ? 0 : (await RawAsync()).Values.Sum();

    public async Task<List<CartLine>> GetLinesAsync()
    {
        var raw = await RawAsync();
        var products = await _db.Products.Include(p => p.Category).Where(p => raw.Keys.Contains(p.Id)).ToListAsync();
        return products.Select(p => new CartLine(p, raw[p.Id])).OrderBy(l => l.Product.Name).ToList();
    }

    // Returns null on success, or an error message the page can show.
    public async Task<string?> AddAsync(int productId, int quantity)
    {
        if (IsAdmin) return "Admin accounts can't shop. Log in as a customer to buy perfumes.";
        if (quantity < 1) return "The quantity must be at least 1.";
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && !p.IsHidden && !p.IsDeleted);
        if (product == null) return "This perfume is not available.";
        if (product.Stock == 0) return $"{product.Name} is out of stock.";

        var raw = await RawAsync();
        var wanted = raw.GetValueOrDefault(productId) + quantity;
        if (wanted > product.Stock) return $"Only {product.Stock} of {product.Name} in stock, and your cart would have {wanted}.";
        if (wanted > MaxPerLine) return $"You can buy at most {MaxPerLine} of the same perfume.";
        await SaveLineAsync(productId, wanted);
        return null;
    }

    public async Task<string?> SetQuantityAsync(int productId, int quantity)
    {
        if (quantity < 0) return "The quantity can't be negative.";
        if (quantity == 0) { await RemoveAsync(productId); return null; }
        if (quantity > MaxPerLine) return $"You can buy at most {MaxPerLine} of the same perfume.";
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null || product.IsHidden || product.IsDeleted) return "This perfume is no longer available. Please remove it.";
        if (quantity > product.Stock) return $"Only {product.Stock} of {product.Name} in stock.";
        if (!(await RawAsync()).ContainsKey(productId)) return "This perfume is not in your cart.";
        await SaveLineAsync(productId, quantity);
        return null;
    }

    public async Task RemoveAsync(int productId)
    {
        if (CustomerId is int uid)
        {
            await _db.CartItems.Where(c => c.UserId == uid && c.ProductId == productId).ExecuteDeleteAsync();
        }
        else
        {
            var s = ReadSession(); s.Remove(productId); WriteSession(s);
        }
    }

    public async Task ClearAsync()
    {
        if (CustomerId is int uid) await _db.CartItems.Where(c => c.UserId == uid).ExecuteDeleteAsync();
        else Ctx.Session.Remove(SessionKey);
    }

    private async Task SaveLineAsync(int productId, int quantity)
    {
        if (CustomerId is int uid)
        {
            var line = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == uid && c.ProductId == productId);
            if (line == null) _db.CartItems.Add(new CartItem { UserId = uid, ProductId = productId, Quantity = quantity });
            else line.Quantity = quantity;
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) when (line == null)
            {
                // two tabs added the same perfume at the same moment: the line exists now, so update it instead
                _db.ChangeTracker.Clear();
                await _db.CartItems.Where(c => c.UserId == uid && c.ProductId == productId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Quantity, quantity));
            }
        }
        else
        {
            var s = ReadSession(); s[productId] = quantity; WriteSession(s);
        }
    }

    // Called right after login: the guest's session cart is added into the customer's saved cart (capped by stock).
    public async Task MergeGuestCartAsync(int userId)
    {
        var guest = ReadSession();
        if (guest.Count == 0) return;
        var saved = await _db.CartItems.Where(c => c.UserId == userId).ToListAsync();
        var stock = await _db.Products.Where(p => guest.Keys.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Stock);
        foreach (var (pid, qty) in guest)
        {
            if (!stock.ContainsKey(pid)) continue;
            var line = saved.FirstOrDefault(c => c.ProductId == pid);
            var total = Math.Min(Math.Min((line?.Quantity ?? 0) + qty, stock[pid]), MaxPerLine);
            if (total <= 0) continue;
            if (line == null) _db.CartItems.Add(new CartItem { UserId = userId, ProductId = pid, Quantity = total });
            else line.Quantity = total;
        }
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { _db.ChangeTracker.Clear(); }   // the login was sent twice: the other request already moved the cart
        Ctx.Session.Remove(SessionKey);
    }
}
