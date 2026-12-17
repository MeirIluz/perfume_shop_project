using System.ComponentModel.DataAnnotations;

namespace PerfumeShop.Models;

// A registered account. Passwords are never stored, only a salted hash (ASP.NET Core's PasswordHasher).
public class User
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    // "Admin" or "Customer"
    [Required, StringLength(20)]
    public string Role { get; set; } = Roles.Customer;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Order> Orders { get; set; } = new();
    public List<CartItem> CartItems { get; set; } = new();
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
