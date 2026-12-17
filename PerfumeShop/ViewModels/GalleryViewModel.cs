using PerfumeShop.Models;

namespace PerfumeShop.ViewModels;

// What the gallery page needs: the visible perfumes
// and the perfumes split into rows of 4 for the color-flow theme.
public class GalleryViewModel
{
    public List<Product> Products { get; set; } = new();

    public IEnumerable<Product[]> Rows => Products.Chunk(4);

    // 4 colors for one row; a short last row repeats its last color
    public static string[] RowColors(Product[] row) =>
        Enumerable.Range(0, 4).Select(i => row[Math.Min(i, row.Length - 1)].ColorHex).ToArray();
}

