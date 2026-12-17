using PerfumeShop.Models;

namespace PerfumeShop.ViewModels;

// What the gallery page needs: the visible perfumes, grouped into one titled
// section per category, each section split into rows of 4 for the color-flow theme.
public class GalleryViewModel
{
    public List<Product> Products { get; set; } = new();

    // Scent chips: every accord to choose from, and the one currently selected (null = all)
    public List<string> AllAccords { get; set; } = new();
    public string? Accord { get; set; }

    public IEnumerable<IGrouping<string, Product>> Sections =>
        Products.GroupBy(p => p.Category?.Name ?? "Other");

    public static IEnumerable<Product[]> Rows(IEnumerable<Product> products) => products.Chunk(4);

    // 4 colors for one row; a short last row repeats its last color
    public static string[] RowColors(Product[] row) =>
        Enumerable.Range(0, 4).Select(i => row[Math.Min(i, row.Length - 1)].ColorHex).ToArray();
}
