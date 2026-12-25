using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;

namespace PerfumeShop.Services;

// Cancelling an order puts its bottles back on the shelf. Used by customers (My orders) and by the admin.
public static class OrderCancellation
{
    // An order can be cancelled only before it ships.
    public static bool CanCancel(OrderStatus s) => s is OrderStatus.Pending or OrderStatus.Processing;

    // ownerId = the customer's id (they may cancel only their own orders); null when the admin cancels.
    // Returns null on success, otherwise the reason it was refused.
    public static async Task<string?> CancelAsync(ShopDbContext db, int orderId, int? ownerId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        // Conditional update, like the checkout: "set Cancelled only if it is still Pending or Processing".
        // A double click sends two requests, but only the first one changes a row, so stock goes back exactly once.
        int changed = await db.Orders
            .Where(o => o.Id == orderId && (ownerId == null || o.UserId == ownerId)
                        && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing))
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Cancelled));
        if (changed == 0)
        {
            await tx.RollbackAsync();
            var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId && (ownerId == null || o.UserId == ownerId));
            return order == null ? "That order doesn't exist."
                : order.Status == OrderStatus.Cancelled ? $"Order #{orderId} is already cancelled."
                : $"Order #{orderId} has already been {order.Status.ToString().ToLower()}, so it can't be cancelled.";
        }

        // put every line's quantity back into stock (also for perfumes removed from the shop since)
        foreach (var item in await db.OrderItems.Where(i => i.OrderId == orderId).ToListAsync())
            await db.Products.Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + item.Quantity));

        await tx.CommitAsync();
        return null;
    }
}
