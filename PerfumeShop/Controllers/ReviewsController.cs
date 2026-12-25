using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;

namespace PerfumeShop.Controllers;

// Reviews by purchasers. The "did you buy it?" check is done here on the server, not only by hiding the form.
[Authorize(Roles = Roles.Customer)]
public class ReviewsController : Controller
{
    private readonly ShopDbContext _db;

    public ReviewsController(ShopDbContext db)
    {
        _db = db;
    }

    // true when this customer has the perfume in an order that wasn't cancelled
    public static Task<bool> HasBoughtAsync(ShopDbContext db, int userId, int productId) =>
        db.OrderItems.AnyAsync(i => i.ProductId == productId && i.Order!.UserId == userId && i.Order.Status != OrderStatus.Cancelled);

    // POST /Reviews/Add   form: productId, rating, text
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([Bind("ProductId,Rating,Text")] Review review)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var back = Url.Action("Details", "Products", new { id = review.ProductId }) + "#reviews";

        if (!await _db.Products.AnyAsync(p => p.Id == review.ProductId && !p.IsHidden && !p.IsDeleted)) return NotFound();
        if (!await HasBoughtAsync(_db, userId, review.ProductId))
            TempData["Error"] = "Only customers who bought this perfume can review it.";
        else if (await _db.Reviews.AnyAsync(r => r.UserId == userId && r.ProductId == review.ProductId))
            TempData["Error"] = "You've already reviewed this perfume.";
        else if (!ModelState.IsValid)
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
        else
        {
            review.UserId = userId;
            review.Text = review.Text.Trim();
            review.CreatedAt = DateTime.Now;
            _db.Reviews.Add(review);
            try
            {
                await _db.SaveChangesAsync();
                TempData["Message"] = "Thank you, your review is up.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "You've already reviewed this perfume.";   // the same form sent twice at once
            }
        }
        return Redirect(back);
    }
}
