using System.ComponentModel.DataAnnotations;

namespace PerfumeShop.Models;

// A customer's review of a perfume. Only someone who bought it (in an order that wasn't cancelled) may write one,
// and only one per perfume (unique index on UserId + ProductId).
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    [Range(1, 5, ErrorMessage = "Please pick 1 to 5 stars.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Please write a few words."), StringLength(600, MinimumLength = 3, ErrorMessage = "Reviews are 3 to 600 characters.")]
    public string Text { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
