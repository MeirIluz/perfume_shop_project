using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Models;

namespace PerfumeShop.Data;

// Runs once at startup: if there are no users yet, it creates demo accounts and a few past orders
// (so "popularity" sorting and the admin pages have real data to show at the defense).
// Passwords can't go in HasData because each hash has a random salt, so this runs in code instead.

public static class DbSeeder
{
    public static async Task SeedAsync(ShopDbContext db, IPasswordHasher<User> hasher)
    {
        if (await db.Users.AnyAsync()) return;

        User Make(string name, string email, string role, string password)
        {
            var u = new User { FullName = name, Email = email, Role = role, CreatedAt = new DateTime(2026, 11, 20) };
            u.PasswordHash = hasher.HashPassword(u, password);
            return u;
        }

        var admin = Make("Meir Iluz", "admin@perfumeshop.local", Roles.Admin, "Admin#2026");
        var liyam = Make("li-yam Cohen", "li.yam@gmail.com", Roles.Admin, "Perfume#2026");
        var Moshe = Make("Moshe Iluz", "Moshe.Iluz@gmail.com", Roles.Customer, "Perfume#2026");
        var Shaked = Make("Shaked Iluz", "Shaked.Iluz@gmail.com", Roles.Customer, "Perfume#2026");
        db.Users.AddRange(admin, liyam, Moshe, Shaked);
        await db.SaveChangesAsync();

        // past orders: (customer, days ago, status, [(productId, qty)]) - customers only, admins don't shop
        var history = new (User U, int Days, OrderStatus S, (int P, int Q)[] Items)[]
        {
            (Moshe, 20, OrderStatus.Delivered, new[] { (1, 1), (2, 1) }),
            (Moshe, 3, OrderStatus.Processing, new[] { (1, 1), (20, 1) }),
            (Shaked, 15, OrderStatus.Delivered, new[] { (22, 1), (12, 2) }),
            (Shaked, 1, OrderStatus.Pending, new[] { (1, 1), (9, 1) }),
        };
        var products = await db.Products.ToDictionaryAsync(p => p.Id);
        foreach (var h in history)
        {
            var order = new Order
            {
                UserId = h.U.Id, CheckoutId = Guid.NewGuid(), Status = h.S,
                CreatedAt = DateTime.Today.AddDays(-h.Days).AddHours(14),
                Items = h.Items.Select(i => new OrderItem
                {
                    ProductId = i.P, ProductName = products[i.P].Name, UnitPrice = products[i.P].Price, Quantity = i.Q
                }).ToList(),
            };
            order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity);
            db.Orders.Add(order);
        }
        await db.SaveChangesAsync();
    }
}
