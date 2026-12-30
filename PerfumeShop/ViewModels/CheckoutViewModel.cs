using System.ComponentModel.DataAnnotations;
using PerfumeShop.Services;

namespace PerfumeShop.ViewModels;

// The checkout page. The card fields exist only to simulate a payment: they are checked and then
// thrown away, never saved to the database or written to logs.
public class CheckoutViewModel : IValidatableObject
{
    // A new id is created each time the checkout page opens. The order saved for it gets this id,
    // and the database allows each id only once, so a double-click or refresh can't create a second order.
    public Guid CheckoutId { get; set; }

    // true = buying a single perfume with "Buy Now" (the cart is left untouched)
    public bool BuyNow { get; set; }

    // the perfume of this Buy Now page. Kept in the form, so two Buy Now tabs can't mix up their perfumes
    public int? ProductId { get; set; }

    // the total the customer saw. Never used for charging, only compared with the total the server calculates
    public decimal? ShownTotal { get; set; }

    [Required(ErrorMessage = "Please enter the name on the card."), StringLength(60)]
    [Display(Name = "Name on card")]
    public string CardholderName { get; set; } = "";

    [Required(ErrorMessage = "Please enter a card number.")]
    [RegularExpression(@"^[\d ]{13,23}$", ErrorMessage = "A card number has 13 to 19 digits.")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = "";

    [Required(ErrorMessage = "Please enter the expiry date.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])/\d{2}$", ErrorMessage = "Use the format MM/YY, e.g. 08/28.")]
    [Display(Name = "Expiry (MM/YY)")]
    public string Expiry { get; set; } = "";

    [Required(ErrorMessage = "Please enter the 3-digit security code.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "The security code has 3 digits.")]
    [Display(Name = "CVV")]
    public string Cvv { get; set; } = "";

    // filled by the controller for display (never trusted from the form)
    public List<CartLine> Lines { get; set; } = new();
    public decimal Total { get; set; }

    public string Digits => new((CardNumber ?? "").Where(char.IsDigit).ToArray());

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Digits.Length is >= 13 and <= 19 && !PaymentSimulator.LuhnValid(Digits))
            yield return new ValidationResult("This card number is not valid (check digit failed).", new[] { nameof(CardNumber) });

        if (System.Text.RegularExpressions.Regex.IsMatch(Expiry, @"^(0[1-9]|1[0-2])/\d{2}$"))
        {
            var month = int.Parse(Expiry[..2]);
            var year = 2000 + int.Parse(Expiry[3..]);
            var lastDay = new DateTime(year, month, 1).AddMonths(1).AddDays(-1);
            if (lastDay < DateTime.Today)
                yield return new ValidationResult("This card has expired.", new[] { nameof(Expiry) });
        }
    }
}
