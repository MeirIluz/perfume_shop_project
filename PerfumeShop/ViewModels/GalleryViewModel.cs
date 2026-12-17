using System.ComponentModel.DataAnnotations;
using PerfumeShop.Models;

namespace PerfumeShop.ViewModels;

// What the gallery page needs: the visible perfumes, grouped into one titled
// section per category, each section split into rows of 4 for the color-flow theme.
public class GalleryViewModel
{
    public List<Product> Products { get; set; } = new();
    public GalleryFilter Filter { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    // Scent chips: every accord to choose from
    public List<string> AllAccords { get; set; } = new();

    // units sold per product id (from paid orders), shown when sorting by popularity
    public Dictionary<int, int> Sold { get; set; } = new();

    // Unsorted: one section per category. Sorted: one single list, so the order is visible across categories.
    public IEnumerable<IGrouping<string, Product>> Sections =>
        string.IsNullOrEmpty(Filter.Sort)
            ? Products.GroupBy(p => p.Category?.Name ?? "Other")
            : Products.GroupBy(_ => GalleryFilter.SortNames.GetValueOrDefault(Filter.Sort!, "Results"));

    public static IEnumerable<Product[]> Rows(IEnumerable<Product> products) => products.Chunk(4);

    // 4 colors for one row; a short last row repeats its last color
    public static string[] RowColors(Product[] row) =>
        Enumerable.Range(0, 4).Select(i => row[Math.Min(i, row.Length - 1)].ColorHex).ToArray();
}

// Search, filter and sort options. They arrive as GET query-string values (?q=rose&maxPrice=200&sort=price_asc),
// so every result page is a normal link that can be bookmarked or shared.
public class GalleryFilter : IValidatableObject
{
    [StringLength(60)]
    public string? Q { get; set; }                 // full or partial name, category or keyword

    public int? CategoryId { get; set; }

    [Range(0, 100000, ErrorMessage = "The minimum price can't be negative.")]
    public decimal? MinPrice { get; set; }

    [Range(0, 100000, ErrorMessage = "The maximum price can't be negative.")]
    public decimal? MaxPrice { get; set; }

    public bool InStock { get; set; }               // only available products
    public bool OnSale { get; set; }                // only products with an active discount
    public string? Accord { get; set; }             // scent chip

    public string? Sort { get; set; }               // price_asc, price_desc, popular

    public static readonly Dictionary<string, string> SortNames = new()
    {
        ["price_asc"] = "Price: low to high",
        ["price_desc"] = "Price: high to low",
        ["popular"] = "Most popular",
    };

    public bool IsActive => !string.IsNullOrWhiteSpace(Q) || CategoryId != null || MinPrice != null || MaxPrice != null
                            || InStock || OnSale || !string.IsNullOrEmpty(Accord) || !string.IsNullOrEmpty(Sort);

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (MinPrice != null && MaxPrice != null && MinPrice > MaxPrice)
            yield return new ValidationResult("The minimum price is higher than the maximum price.", new[] { nameof(MinPrice) });
        if (Sort != null && !SortNames.ContainsKey(Sort))
            yield return new ValidationResult("Unknown sort option.", new[] { nameof(Sort) });
    }
}
