using Microsoft.AspNetCore.Mvc;
using PerfumeShop.Services;

namespace PerfumeShop.Controllers;

public class CartController : Controller
{
    private readonly CartService _cart;

    public CartController(CartService cart)
    {
        _cart = cart;
    }

    // GET /Cart
    public async Task<IActionResult> Index() => View(await _cart.GetLinesAsync());

    // POST /Cart/Add
    // Sent two ways: by site.js with fetch() (it asks for JSON and plays the flying-bottle animation),
    // or as a normal form post when JavaScript is off (then we redirect back with a message).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        // "abc" or an empty quantity fails model binding; without this check it would silently count as 1
        var error = ModelState.IsValid ? await _cart.AddAsync(productId, quantity) : "Please enter the quantity as a whole number.";
        if (WantsJson)
        {
            if (error != null) return BadRequest(new { ok = false, message = error });   // HTTP 400 + JSON
            return Json(new { ok = true, count = await _cart.CountAsync() });             // HTTP 200 + JSON
        }
        if (error != null) TempData["Error"] = error; else TempData["Message"] = "Added to your cart.";
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity, string? returnUrl = null)
    {
        // an empty or invalid number would arrive as 0, and 0 removes the line, so refuse it first
        var error = ModelState.IsValid ? await _cart.SetQuantityAsync(productId, quantity) : "Please enter the quantity as a whole number.";
        if (error != null) TempData["Error"] = error;
        else if (quantity == 0) TempData["Message"] = "Removed from your cart.";
        else if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl!);   // "Go to checkout" was clicked right after typing
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        await _cart.RemoveAsync(productId);
        TempData["Message"] = "Removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    private bool WantsJson => Request.Headers.Accept.ToString().Contains("application/json");
}
