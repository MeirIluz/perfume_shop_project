using Microsoft.EntityFrameworkCore;
using PerfumeShop.Models;

namespace PerfumeShop.Data;

public class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
