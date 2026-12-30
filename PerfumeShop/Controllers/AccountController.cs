using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;
using PerfumeShop.ViewModels;

namespace PerfumeShop.Controllers;

// Register / log in / log out with cookie authentication:
// after a correct password the server sends an encrypted, HttpOnly, Secure cookie holding the user's id, name and role.
// The browser sends it back with every request, and [Authorize] checks it on the server.
public class AccountController : Controller
{
    private readonly ShopDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly CartService _cart;

    public AccountController(ShopDbContext db, IPasswordHasher<User> hasher, CartService cart)
    {
        _db = db;
        _hasher = hasher;
        _cart = cart;
    }

    [HttpGet]
    public async Task<IActionResult> Register() { await PickMuseAsync(); return View(new RegisterViewModel()); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        // an empty box arrives as null, so check the form before touching the values
        if (!ModelState.IsValid) { await PickMuseAsync(); return View(vm); }

        var email = vm.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(vm.Email), "An account with this email already exists. Try logging in.");
        if (!ModelState.IsValid) { await PickMuseAsync(); return View(vm); }

        // new accounts are always customers; admins exist only from the database seed
        var user = new User { FullName = vm.FullName.Trim(), Email = email, Role = Roles.Customer };
        user.PasswordHash = _hasher.HashPassword(user, vm.Password);
        _db.Users.Add(user);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // the form was sent twice at the same moment: the unique Email index refused the second account
            ModelState.AddModelError(nameof(vm.Email), "An account with this email already exists. Try logging in.");
            await PickMuseAsync();
            return View(vm);
        }

        await SignInAsync(user, false);
        TempData["Message"] = $"Welcome, {user.FullName}! Your account is ready.";
        return RedirectToAction("Index", "Products");
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl) { await PickMuseAsync(); return View(new LoginViewModel { ReturnUrl = returnUrl }); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) { await PickMuseAsync(); return View(vm); }

        var email = vm.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        // same message for "no such email" and "wrong password", so nobody can probe which emails exist
        if (user == null || _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Wrong email or password.");
            await PickMuseAsync();
            return View(vm);
        }

        await SignInAsync(user, vm.RememberMe);
        TempData["Message"] = $"Welcome back, {user.FullName}!";

        // only redirect to addresses inside this site (prevents "open redirect" tricks)
        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);
        return user.Role == Roles.Admin ? RedirectToAction("Index", "Admin") : RedirectToAction("Index", "Products");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        TempData["Message"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    // shown when a logged-in customer tries to open an admin page (HTTP 403)
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // The login and register pages show one perfume from the shop, a different one on each visit
    private async Task PickMuseAsync()
    {
        var ids = await _db.Products.Where(p => !p.IsHidden && !p.IsDeleted && p.ImageUrl != null).Select(p => p.Id).ToListAsync();
        if (ids.Count > 0) ViewBag.Muse = await _db.Products.FindAsync(ids[Random.Shared.Next(ids.Count)]);
    }

    private async Task SignInAsync(User user, bool remember)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = remember });

        // a guest's cart (kept in the session) moves into the customer's saved cart
        if (user.Role == Roles.Customer) await _cart.MergeGuestCartAsync(user.Id);
    }
}
