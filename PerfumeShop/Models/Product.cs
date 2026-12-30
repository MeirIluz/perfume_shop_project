using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PerfumeShop.Models;

public class Product : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Brand is required")]
    [StringLength(60)]
    public string Brand { get; set; } = "";

    [Required(ErrorMessage = "Description is required")]
    [StringLength(1000)]
    public string Description { get; set; } = "";

    // null = no photo yet, the views draw a bottle placeholder in ColorHex instead
    [StringLength(300)]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0.01, 100000, ErrorMessage = "Price must be greater than 0")]
    public decimal Price { get; set; }

    public const int MaxStock = 100000;

    [Range(0, MaxStock, ErrorMessage = "Stock must be between 0 and 100,000")]
    public int Stock { get; set; }

    // Simple text field (notes, size, concentration...) - the AI assistant reads this
    [Required(ErrorMessage = "Specifications are required")]
    [StringLength(2000)]
    public string Specifications { get; set; } = "";

    // Main accords with strength 1-100, e.g. "woody:100, vanilla:80, citrus:55"
    [Required(ErrorMessage = "Main accords are required, e.g. woody:100, vanilla:80")]
    [StringLength(500)]
    [RegularExpression(@"^\s*([a-z ]+:\s*\d{1,3}\s*(,\s*|$))*$", ErrorMessage = "Accords must look like: woody:100, vanilla:80")]
    public string Accords { get; set; } = "";

    public List<(string Name, int Strength)> AccordList =>
        (Accords ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(a => a.Split(':', StringSplitOptions.TrimEntries))
            .Where(a => a.Length == 2 && int.TryParse(a[1], out _))
            .Select(a => (a[0], Math.Clamp(int.Parse(a[1]), 1, 100)))
            .OrderByDescending(a => a.Item2)
            .ToList();

    // Main color of the bottle/juice, used by the gallery color-flow theme
    [Required]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Color must look like #A1B2C3")]
    public string ColorHex { get; set; } = "#999999";

    public bool IsHidden { get; set; }   // admin hid it: not in catalog/AI
    public bool IsDeleted { get; set; }  // "removed": kept in DB so old orders still work

    [Column(TypeName = "decimal(10,2)")]
    public decimal? DiscountPrice { get; set; }
    public DateTime? DiscountStart { get; set; }
    public DateTime? DiscountEnd { get; set; }

    public bool IsDiscountActive(DateTime now) =>
        DiscountPrice != null && DiscountStart <= now && now <= DiscountEnd;

    public decimal CurrentPrice(DateTime now) => IsDiscountActive(now) ? DiscountPrice!.Value : Price;

    public bool InStock => Stock > 0;

    // Server-side rules from the brief that need more than one field
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        bool anyDiscount = DiscountPrice != null || DiscountStart != null || DiscountEnd != null;
        if (!anyDiscount) yield break;

        if (DiscountPrice == null || DiscountStart == null || DiscountEnd == null)
            yield return new ValidationResult("A discount needs a price, a start date and an end date",
                new[] { nameof(DiscountPrice) });
        else
        {
            if (DiscountPrice < 0.01m || DiscountPrice >= Price)
                yield return new ValidationResult("Discount price must be at least $0.01 and below the regular price",
                    new[] { nameof(DiscountPrice) });
            if (DiscountEnd <= DiscountStart)
                yield return new ValidationResult("Discount end must be after its start",
                    new[] { nameof(DiscountEnd) });
            else if ((DiscountEnd.Value - DiscountStart.Value).TotalDays > 7)
                yield return new ValidationResult("A discount can last at most 7 days",
                    new[] { nameof(DiscountEnd) });
        }
    }
}
