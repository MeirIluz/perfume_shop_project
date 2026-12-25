using Microsoft.EntityFrameworkCore;
using PerfumeShop.Models;

namespace PerfumeShop.Data;

public class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

        // the same checkout can only ever become one order
        modelBuilder.Entity<Order>().HasIndex(o => o.CheckoutId).IsUnique();
        modelBuilder.Entity<Order>().Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        modelBuilder.Entity<Order>().HasOne(o => o.User).WithMany(u => u.Orders)
            .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);

        // order lines keep pointing at their product forever (products are only soft-deleted)
        modelBuilder.Entity<OrderItem>().HasOne(i => i.Product).WithMany()
            .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

        // one cart line per product per customer; quantities are added together
        modelBuilder.Entity<CartItem>().HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();
        modelBuilder.Entity<CartItem>().HasOne(c => c.Product).WithMany()
            .HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.Restrict);

        // one review per customer per perfume
        modelBuilder.Entity<Review>().HasIndex(r => new { r.UserId, r.ProductId }).IsUnique();
        modelBuilder.Entity<Review>().HasOne(r => r.Product).WithMany()
            .HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Review>().HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Review>().ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));

        modelBuilder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        // Products are never really deleted (IsDeleted), so block cascading deletes
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

        // The database itself refuses negative stock, even if a bug slips past the C# checks
        modelBuilder.Entity<Product>().ToTable(t => t.HasCheckConstraint("CK_Product_Stock", "[Stock] >= 0"));

        modelBuilder.Entity<Category>().HasData(SeedData.Categories);
        modelBuilder.Entity<Product>().HasData(SeedData.Products);
    }
}
