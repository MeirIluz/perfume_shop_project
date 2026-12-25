using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PerfumeShop.Models;

public enum OrderStatus { Pending, Processing, Shipped, Delivered, Cancelled }

// An order exists only after a successful (simulated) payment.
public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    // One id per checkout page. It is unique in the database, so confirming the same checkout twice
    // (double-click, refresh) can never create a second order.
    public Guid CheckoutId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Total { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}

// One line of an order. Name and price are copied at the moment of purchase, so the order
// stays correct even if the product is later edited, discounted or removed.
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, StringLength(100)]
    public string ProductName { get; set; } = "";

    [Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

// A customer's saved cart line (guests keep their cart in the session until they log in).
public class CartItem
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; }
}
