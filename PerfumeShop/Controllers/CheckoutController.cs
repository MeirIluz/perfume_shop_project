using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;
using PerfumeShop.ViewModels;

namespace PerfumeShop.Controllers;

// Checkout + simulated payment. Only logged-in customers, only over HTTPS.
[RequireHttps]
public class CheckoutController : Controller
{
    private const string BuyNowKey = "buynow";   // session: the product id chosen with "Buy Now"
    private readonly ShopDbContext _db;
    private readonly CartService _cart;

    public CheckoutController(ShopDbContext db, CartService cart)
    {
        _db = db;
        _cart = cart;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // POST /Checkout/BuyNow: remember the perfume, then go to checkout (guests log in first and come back)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(int productId)
    {
        if (User.IsInRole(Roles.Admin)) { TempData["Error"] = "Admin accounts can't shop. Log in as a customer to buy perfumes."; return RedirectToAction("Index", "Products"); }
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == productId && !x.IsHidden && !x.IsDeleted);
        if (p == null || p.Stock == 0)
        {
            TempData["Error"] = p == null ? "This perfume is not available." : $"{p.Name} is out of stock.";
            return RedirectToAction("Index", "Products");
        }
        HttpContext.Session.SetInt32(BuyNowKey, productId);
        return RedirectToAction(nameof(Index), new { buyNow = true });
    }

    // GET /Checkout (the cart) or /Checkout?buyNow=true (one perfume)
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Index(bool buyNow = false)
    {
        var vm = new CheckoutViewModel { CheckoutId = Guid.NewGuid(), BuyNow = buyNow };
        var error = await FillLinesAsync(vm);
        if (error != null) { TempData["Error"] = error; return buyNow ? RedirectToAction("Index", "Products") : RedirectToAction("Index", "Cart"); }
        return View(vm);
    }

    // GET /Checkout/Confirm: someone pressed Enter in the address bar after a declined card, or logged in again
    // in the middle of paying. There is nothing to confirm in a GET, so open a fresh checkout page.
    [HttpGet, Authorize(Roles = Roles.Customer)]
    public IActionResult Confirm(bool buyNow = false) => RedirectToAction(nameof(Index), new { buyNow });

    // POST /Checkout/Confirm: the "Confirm Payment" button
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Confirm(CheckoutViewModel vm)
    {
        // 1. Same checkout confirmed again (double-click / refresh / back+resubmit)? Show the order it already made.
        if (await ExistingOrderAsync(vm.CheckoutId) is int done) return RedirectToAction(nameof(Done), new { id = done });

        // a missing or edited checkout id can't protect against paying twice: give the page a new one and ask again
        if (vm.CheckoutId == Guid.Empty) RenewCheckoutId(vm);

        // 2. Recalculate everything on the server: current prices, discounts and stock. Nothing from the form is trusted.
        var error = await FillLinesAsync(vm);
        if (error != null)
        {
            // a double-click's first request may have just bought the last bottle or emptied the cart: show its order
            if (await ExistingOrderAsync(vm.CheckoutId) is int first) return RedirectToAction(nameof(Done), new { id = first });
            ModelState.AddModelError("", error);
        }
        // the price or the cart changed after the page was opened: show the new total and let the customer confirm again
        else if (vm.ShownTotal != vm.Total)
            ModelState.AddModelError("", $"Your order changed since you opened this page. The total is now {vm.Total:C}. Nothing was charged; please check it and confirm again.");
        if (!ModelState.IsValid) return View("Index", vm);

        // 3. Simulated payment. A declined card stops here: no order, no stock change.
        var (approved, message) = PaymentSimulator.Charge(vm.Digits, vm.Total);
        if (!approved)
        {
            ModelState.AddModelError("", message);
            return View("Index", vm);
        }

        // 4. One database transaction: take the stock and save the order together, or nothing at all.
        await using var tx = await _db.Database.BeginTransactionAsync();
        foreach (var line in vm.Lines)
        {
            var id = line.Product.Id; var qty = line.Quantity;
            // Conditional update = "take qty only if there are still at least qty left", done by SQL Server in one step.
            // If two customers race for the last bottle, the second update finds Stock = 0 and changes 0 rows.
            int changed = await _db.Products
                .Where(p => p.Id == id && p.Stock >= qty && !p.IsHidden && !p.IsDeleted)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - qty));
            if (changed == 0)
            {
                await tx.RollbackAsync();
                if (await ExistingOrderAsync(vm.CheckoutId) is int first) return RedirectToAction(nameof(Done), new { id = first });
                ModelState.AddModelError("", $"Sorry, {line.Product.Name} just sold out or has fewer than {qty} left. Your payment was cancelled and nothing was charged.");
                await FillLinesAsync(vm);
                return View("Index", vm);
            }
        }

        var now = DateTime.Now;
        var order = new Order
        {
            UserId = UserId,
            CheckoutId = vm.CheckoutId,
            CreatedAt = now,
            Status = OrderStatus.Pending,
            Total = vm.Total,
            Items = vm.Lines.Select(l => new OrderItem
            {
                ProductId = l.Product.Id, ProductName = l.Product.Name, UnitPrice = l.UnitPrice(now), Quantity = l.Quantity
            }).ToList(),
        };
        _db.Orders.Add(order);
        try
        {
            await _db.SaveChangesAsync();   // the unique CheckoutId index rejects a second order for the same checkout
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            // two copies of the same confirmation arrived at the same moment: the other one already made the order
            await tx.RollbackAsync();
            _db.ChangeTracker.Clear();
            if (await ExistingOrderAsync(vm.CheckoutId) is int other) return RedirectToAction(nameof(Done), new { id = other });
            // the id belongs to another customer's order (only possible if the form was edited)
            if (!await _db.Orders.AnyAsync(o => o.CheckoutId == vm.CheckoutId)) throw;
            RenewCheckoutId(vm);
            return View("Index", vm);
        }

        if (vm.BuyNow) HttpContext.Session.Remove(BuyNowKey);
        else await _cart.ClearAsync();

        // Post/Redirect/Get: refreshing the next page only reloads it, it can't post the payment again
        return RedirectToAction(nameof(Done), new { id = order.Id });
    }

    // GET /Checkout/Done/5: thank-you page (only for the customer who owns the order)
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Done(int id)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order == null) return NotFound();
        return View(order);
    }

    private void RenewCheckoutId(CheckoutViewModel vm)
    {
        vm.CheckoutId = Guid.NewGuid();
        ModelState.Remove(nameof(vm.CheckoutId));   // otherwise the page would show the old value again
        ModelState.AddModelError("", "This checkout page was out of date, so it was renewed. Nothing was charged; please confirm again.");
    }

    // The order this checkout page already created, if any
    private Task<int?> ExistingOrderAsync(Guid checkoutId) =>
        _db.Orders.Where(o => o.CheckoutId == checkoutId && o.UserId == UserId).Select(o => (int?)o.Id).FirstOrDefaultAsync();

    // Builds the lines being bought, with current prices. Returns an error message if something can't be bought.
    private async Task<string?> FillLinesAsync(CheckoutViewModel vm)
    {
        var now = DateTime.Now;
        if (vm.BuyNow)
        {
            // opening the page: the perfume comes from the session; confirming: from the form of that same page
            var pid = vm.ProductId ??= HttpContext.Session.GetInt32(BuyNowKey);
            var p = pid == null ? null : await _db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == pid);
            if (p == null) return "Your Buy Now choice expired. Please choose the perfume again.";
            vm.Lines = new() { new CartLine(p, 1) };
        }
        else
        {
            vm.Lines = await _cart.GetLinesAsync();
            if (vm.Lines.Count == 0) return "Your cart is empty.";
        }

        foreach (var l in vm.Lines)
        {
            if (l.Product.IsHidden || l.Product.IsDeleted) return $"{l.Product.Name} is no longer sold. Please remove it from your cart.";
            if (l.Product.Stock == 0) return $"{l.Product.Name} is out of stock. Please remove it from your cart.";
            if (l.Quantity > l.Product.Stock) return $"Only {l.Product.Stock} of {l.Product.Name} left, but you asked for {l.Quantity}. Please change the quantity.";
        }
        vm.Total = vm.Lines.Sum(l => l.LineTotal(now));
        return null;
    }
}
