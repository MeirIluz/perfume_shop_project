namespace PerfumeShop.Services;

// No real payment happens. To make success and failure easy to show at the defense,
// the result depends only on the test card number:
//   4242 4242 4242 4242  -> payment approved
//   4000 0000 0000 0002  -> payment declined ("insufficient funds")
//   any other valid card -> approved
// (These are the well-known public test numbers that payment sandboxes use; they are not real cards.)
public static class PaymentSimulator
{
    public const string DeclinedTestCard = "4000000000000002";

    public static (bool Approved, string Message) Charge(string cardDigits, decimal amount)
    {
        if (amount <= 0) return (false, "There is nothing to pay.");
        if (cardDigits == DeclinedTestCard) return (false, "Payment declined by the bank (insufficient funds). Nothing was charged and no stock was taken. Try another card.");
        return (true, "Payment approved.");
    }

    // Luhn check: the last digit of every real card number is a checksum of the others
    public static bool LuhnValid(string digits)
    {
        int sum = 0;
        bool dbl = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (dbl) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
            dbl = !dbl;
        }
        return sum % 10 == 0;
    }
}
