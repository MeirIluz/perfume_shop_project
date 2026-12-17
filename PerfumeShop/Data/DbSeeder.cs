using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Models;

namespace PerfumeShop.Data;

// Runs once at startup: if there are no users yet, it creates demo accounts and a few past orders
// (so "popularity" sorting and the admin pages have real data to show at the defense).
// Passwords can't go in HasData because each hash has a random salt, so this runs in code instead.
//
// Demo logins (local course project only):
//   Admin:     admin@perfumeshop.local   /  Admin#2026
//   Customers: noa.levi@gmail.com, daniel.cohen@gmail.com, maya.friedman@gmail.com  /  Perfume#2026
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

        var admin = Make("Shira Ben-David", "admin@perfumeshop.local", Roles.Admin, "Admin#2026");
        var noa = Make("Noa Levi", "noa.levi@gmail.com", Roles.Customer, "Perfume#2026");
        var daniel = Make("Daniel Cohen", "daniel.cohen@gmail.com", Roles.Customer, "Perfume#2026");
        var maya = Make("Maya Friedman", "maya.friedman@gmail.com", Roles.Customer, "Perfume#2026");
        db.Users.AddRange(admin, noa, daniel, maya);
        await db.SaveChangesAsync();

        // past orders: (customer, days ago, status, [(productId, qty)])
        var history = new (User U, int Days, OrderStatus S, (int P, int Q)[] Items)[]
        {
            (noa, 25, OrderStatus.Delivered, new[] { (10, 1), (13, 1) }),
            (noa, 6, OrderStatus.Shipped, new[] { (22, 1) }),
            (daniel, 20, OrderStatus.Delivered, new[] { (1, 1), (2, 1) }),
            (daniel, 3, OrderStatus.Processing, new[] { (1, 1), (20, 1) }),
            (maya, 15, OrderStatus.Delivered, new[] { (22, 1), (12, 2) }),
            (maya, 1, OrderStatus.Pending, new[] { (1, 1), (9, 1) }),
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
