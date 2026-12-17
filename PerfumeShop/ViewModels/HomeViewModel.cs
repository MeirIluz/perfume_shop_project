using PerfumeShop.Models;

namespace PerfumeShop.ViewModels;

// Home page: the live product count and the "perfume of the day" shown in the hero banner
public class HomeViewModel
{
    public int ProductCount { get; set; }
    public Product? Featured { get; set; }
}
